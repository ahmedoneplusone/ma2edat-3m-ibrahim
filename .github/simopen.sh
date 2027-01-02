#!/bin/bash
# TEMP: opens the simulator app the plain way, and says why it closed if it did
set -uo pipefail
mkdir -p sim; ditto -x -k "$1" sim; APP="$(ls -d sim/*.app)"; ID=com.aw.ma2edat3mibrahim.unity
DEVICE="$(xcrun simctl list devices available -j | jq -r '[.devices[] | .[] | select(.name | test("iPhone"))][0].udid')"
xcrun simctl boot "$DEVICE" || true; xcrun simctl bootstatus "$DEVICE" -b > /dev/null || true
xcrun simctl install "$DEVICE" "$APP"; sleep 10
shot() { xcrun simctl io "$DEVICE" screenshot $1.png > /dev/null 2>&1; sips -r 270 -Z 1100 -s format jpeg $1.png --out $1.jpg > /dev/null 2>&1; echo "PICTURE $1.jpg"; base64 -i $1.jpg | tr -d '\n'; echo; echo END; }
look() {
  echo "=== $1"; xcrun simctl spawn "$DEVICE" launchctl list | grep -i ma2edat || echo "NOT RUNNING"
  DATA="$(xcrun simctl get_app_container "$DEVICE" $ID data)"; echo "--- game log"; grep -v '^$' "$DATA/Documents/maeda.log" 2>/dev/null | cut -c1-260 | head -60
  echo "--- crash reports"; for f in $(ls -t ~/Library/Logs/DiagnosticReports/*ma2edat* 2>/dev/null | head -2); do echo $f; python3 - "$f" <<'P'
import json,sys
t=open(sys.argv[1]).read().split('\n',1); d=json.loads(t[1])
print(d.get('exception'),d.get('termination'),d.get('asi'))
im=d.get('usedImages',[])
for th in d.get('threads',[]):
    if th.get('triggered'):
        for fr in th['frames'][:40]: print('  ',im[fr['imageIndex']].get('name'),fr.get('symbol'),fr.get('symbolLocation'))
P
  done
}
xcrun simctl launch --terminate-running-process "$DEVICE" $ID; for i in 5 15 25; do sleep $i; xcrun simctl spawn "$DEVICE" launchctl list | grep -i ma2edat || echo "not running after $i more"; done
shot plain; look "plain start, purchases on"
SIMCTL_CHILD_MAEDA_AUTOPLAY=1 xcrun simctl launch --terminate-running-process "$DEVICE" $ID; sleep 40; shot autoplay; look "a day by itself, purchases off"
xcrun simctl spawn "$DEVICE" log show --last 6m --style compact --predicate 'process CONTAINS "ma2edat"' 2>/dev/null | grep -iE "storekit|purchas|fault|fatal|terminat|uncaught" | cut -c1-260 | tail -40
