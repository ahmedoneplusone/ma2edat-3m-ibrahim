#!/bin/bash
# the real game on a virtual phone: deleted, brought back, with and without each of the backups. phone.sh <kind> <part>
set -u; export PATH=$ANDROID_HOME/platform-tools:$PATH
P=com.aw.ma2edat3mibrahim.unity; K=$1; APK=trial.apk; T0=$(date +%s)
go(){ # name, steps, seconds
  adb logcat -c; adb shell am start -W -n "$A" --es maeda "$2" --es unity -force-gles > /dev/null; ok
  for i in $(seq 1 90); do adb logcat -d -s Unity:V | grep -q "TRIAL end" && break; sleep 2; done; sleep ${3:-1}
  echo "=== $1   ($(($(date +%s)-T0)) s)"; adb logcat -d -s Unity:V AndroidRuntime:E DEBUG:F | grep -E "TRIAL|\[Maeda\]|FATAL|Exception:|signal " | grep -v "AssetPack\|perf " | cut -c34-520 | head -25
  adb shell pidof $P > /dev/null && echo "running" || echo "NOT RUNNING"; }
shot(){ adb exec-out screencap -p > s.png; convert s.png -resize 1100x -quality 70 $1.jpg; echo "PICTURE $1.jpg"; base64 -w 0 $1.jpg; echo; echo END; }
home(){ adb shell input keyevent HOME; sleep 3; }
stop(){ home; adb shell am force-stop $P; }
again(){ adb uninstall $P > /dev/null; adb install $APK > /dev/null && echo "deleted and installed again"; }
. ./ok.sh; quiet; adb install $APK | tail -1; A=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $P | tail -1)
adb shell bmgr enable true; adb shell settings put secure backup_local_transport_parameters is_encrypted=true
case $2 in
daily)  # Android's own backup alone: the switch is off, so nothing goes to Google's places
  adb shell bmgr transport com.android.localtransport/.LocalTransport
  go "lived, switch off" "off+seed+buy1+home"; home; adb shell bmgr backupnow $P | tail -2          # a stopped app is not backed up
  again; go "after Android's own backup" "home"; stop
  adb shell bmgr wipe com.android.localtransport/.LocalTransport $P
  again; go "nothing anywhere: a new player" "home"; shot home_$K;;
phone)  # Block Store alone
  adb shell bmgr enabled; adb shell bmgr list transports | grep "\*"      # on, but nothing is sent: what comes back is from Block Store
  go "lived, switch on" "on+seed+noads+buy1+wait+buy2+wait"; stop
  again; go "after the phone's own copy" "wait"; stop
  adb shell svc wifi disable; adb shell svc data disable; sleep 3
  go "no connection: earned and bought" "earn+buy1+wait+wait+wait"; stop
  adb shell svc wifi enable; adb shell svc data enable; sleep 5; go "connection back" "wait";;
screens) go "the coin page" "coins" 1; shot coins_$K; stop; go "the settings" "settings" 1; shot settings_$K;;
esac
