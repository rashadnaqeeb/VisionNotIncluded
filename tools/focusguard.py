#!/usr/bin/env python3
"""focusguard.py - keep a launching game from taking the keyboard.

The owner works at this Mac with a screen reader while the tester launches the
game. scripts/run-game.sh starts the game in the background; this is the net
under it, and the measurement. It watches which app is frontmost, about fifty
times a second, and the moment the game or Steam comes to the front it puts
the app that was there before back in front. It follows the person: whatever
other app they switch to becomes the one to give the keyboard back to.

It runs until it is told to stop (SIGTERM or SIGINT) or its launcher is gone, then prints one line
saying whether the keyboard was ever taken, how often and for how long.

    python3 tools/focusguard.py            watch until stopped
    python3 tools/focusguard.py --selftest check the parsing and the bookkeeping, no apps touched
"""
import os
import re
import signal
import subprocess
import sys
import time

GAME_BUNDLE = "unity.Klei.Oxygen Not Included"
STEAM_PREFIX = "com.valvesoftware.steam"
POLL_SECONDS = 0.003


def say(text):
    print("focus guard: " + text, flush=True)


def run(args, timeout=5):
    try:
        return subprocess.run(args, capture_output=True, text=True, timeout=timeout).stdout
    except (OSError, subprocess.TimeoutExpired) as e:
        say("could not run %s: %s" % (args[0], e))
        return ""


def parse(info):
    """(pid, bundle id or None, name) from `lsappinfo info`, or None when there is no pid in it."""
    pid = re.search(r"\bpid = (\d+)", info)
    if not pid:
        return None
    bundle = re.search(r'bundleID="([^"]*)"', info)
    name = re.match(r'\s*"([^"]*)"', info)
    return int(pid.group(1)), bundle.group(1) if bundle else None, name.group(1) if name else "?"


def frontmost():
    asn = run(["lsappinfo", "front"]).strip()
    if not asn:
        return None
    return parse(run(["lsappinfo", "info", asn]))


def takes_the_keyboard(app):
    bundle = app[1] or ""
    return bundle == GAME_BUNDLE or bundle.startswith(STEAM_PREFIX)


def bring_to_front(pid):
    # By process id: the app in front may have no bundle id (a game under Wine).
    run(["osascript", "-e",
         'tell application "System Events" to set frontmost of (first process whose unix id is %d) to true' % pid])


class Guard:
    """What was in front, and how long the keyboard was away. No apps are touched here:
    `give_back` is the only thing that acts, and it is passed in."""

    def __init__(self, give_back, now=time.monotonic):
        self.give_back = give_back
        self.now = now
        self.home = None        # the last app in front that is not the game or Steam
        self.allowed = None     # the game or Steam, if the person was already in it when the watch began
        self.started = False
        self.taken_at = None
        self.taken = 0
        self.total = 0.0
        self.longest = 0.0

    def see(self, app):
        """One look at the frontmost app (None when nothing could be read)."""
        if app is None:
            return
        if not self.started:
            self.started = True
            if takes_the_keyboard(app):
                self.allowed = app[0]
        if takes_the_keyboard(app) and app[0] != self.allowed:
            if self.taken_at is None:
                self.taken_at = self.now()
                self.taken += 1
                say("%s took the keyboard%s" % (app[2], "" if self.home else "; no app to give it back to yet"))
            if self.home:
                self.give_back(self.home[0])
            return
        if self.taken_at is not None:
            lost = self.now() - self.taken_at
            self.taken_at = None
            self.total += lost
            self.longest = max(self.longest, lost)
            say("back with %s after %d ms" % (app[2], round(lost * 1000)))
        self.home = app

    def summary(self):
        if self.taken_at is not None:
            return "stopped while the game or Steam still had the keyboard"
        if self.taken == 0:
            where = self.home[2] if self.home else "where it was"
            return "the keyboard never left %s" % where
        return "the keyboard was taken %d time%s, %d ms in all, longest %d ms" % (
            self.taken, "" if self.taken == 1 else "s", round(self.total * 1000), round(self.longest * 1000))


def selftest():
    wine = '"wine" ASN:0x0-0x15a75a6: (in front) \n    bundleID=[ NULL ] \n    pid = 5092 token=[sess=1 pid=5092]'
    game = '"Oxygen Not Included" ASN:0x0-0x1: \n    bundleID="unity.Klei.Oxygen Not Included"\n    pid = 4214 type="Foreground"'
    steam = '"Steam Helper" ASN:0x0-0x2: \n    bundleID="com.valvesoftware.steam.helper"\n    pid = 77 x'
    edit = '"TextEdit" ASN:0x0-0x3: \n    bundleID="com.apple.TextEdit"\n    pid = 3933 x'
    assert parse(wine) == (5092, None, "wine"), parse(wine)
    assert parse(game) == (4214, GAME_BUNDLE, "Oxygen Not Included"), parse(game)
    assert parse("") is None

    clock = [0.0]
    given = []
    g = Guard(given.append, now=lambda: clock[0])
    g.see(parse(wine))
    g.see(None)
    g.see(parse(game))            # taken: handed back to Wine by pid
    clock[0] = 0.25
    g.see(parse(steam))           # still away: asked again, counted once
    g.see(parse(edit))            # the person moved on: that is home now
    g.see(parse(game))
    clock[0] = 0.35
    g.see(parse(edit))
    assert given == [5092, 5092, 3933], given
    assert g.summary() == "the keyboard was taken 2 times, 350 ms in all, longest 250 ms", g.summary()

    quiet = Guard(given.append)
    quiet.see(parse(edit))
    assert quiet.summary() == "the keyboard never left TextEdit", quiet.summary()

    # The person was in Steam when the watch began: Steam is theirs, the game is not.
    own = Guard(given.append)
    own.see(parse(steam))
    own.see(parse(steam))
    assert own.taken == 0
    own.see(parse(game))
    assert own.taken == 1
    print("focusguard selftest: ok")


def main():
    if "--selftest" in sys.argv[1:]:
        selftest()
        return
    stop = []
    for sig in (signal.SIGTERM, signal.SIGINT):
        signal.signal(sig, lambda *_: stop.append(1))
    guard = Guard(bring_to_front)
    launcher = os.getppid()
    # A launcher that was killed outright cannot stop this: without the check it
    # would go on taking the game away from whoever clicks on it.
    while not stop and os.getppid() == launcher:
        guard.see(frontmost())
        time.sleep(POLL_SECONDS)
    say(guard.summary())


if __name__ == "__main__":
    main()
