#!/bin/bash
# the real game on a virtual phone: deleted, brought back, with and without each of the backups
set -u; export PATH=$ANDROID_HOME/platform-tools:$PATH
P=com.aw.ma2edat3mibrahim.unity; K=$1; APK=trial.apk
A=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $P 2>/dev/null | tail -1)
go(){ # name, steps, seconds
  adb logcat -c; adb shell am start -W -n "$A" --es maeda "$2" --es unity -force-gles > /dev/null; ok
  for i in $(seq 1 90); do adb logcat -d -s Unity:V | grep -q "TRIAL end" && break; sleep 2; done; sleep ${3:-1}
  echo "=== $1"; adb logcat -d -s Unity:V AndroidRuntime:E DEBUG:F | grep -E "TRIAL|backup|FATAL|Exception|signal" | cut -c34-420 | head -25
  adb shell pidof $P > /dev/null && echo "running" || echo "NOT RUNNING"; }
shot(){ adb exec-out screencap -p > s.png; convert s.png -resize 1100x -quality 70 $1.jpg; }
stop(){ adb shell input keyevent HOME; sleep 3; adb shell am force-stop $P; }
again(){ adb uninstall $P > /dev/null; adb install $APK > /dev/null && echo "deleted and installed again"; }
. ./ok.sh; quiet; adb install $APK | tail -1; A=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $P | tail -1); echo "activity $A"
adb shell dumpsys package $P | grep -iE "ALLOW_BACKUP|flags=\[" | head -3
adb shell bmgr enable true; adb shell bmgr transport com.android.localtransport/.LocalTransport
adb shell settings put secure backup_enabled 1; adb shell settings put secure backup_local_transport_parameters is_encrypted=false 

go "1 first start" "home" 2; shot home_$K; stop
adb shell run-as $P ls shared_prefs 2>&1 | head -3
# Android's own backup alone: the switch is off, so nothing goes to Google's places
go "2 lived, switch off" "off+seed+buy1+home"; adb shell input keyevent HOME; sleep 3      # a stopped app is not backed up
adb shell bmgr backupnow $P | tail -4
again; go "3 after Android's own backup" "home"; stop
adb shell bmgr wipe com.android.localtransport/.LocalTransport $P; adb shell bmgr transport com.google.android.gms/.backup.BackupTransportService > /dev/null 2>&1
again; go "4 nothing anywhere: a new player" "home"; stop
# Block Store alone
go "5 lived, switch on" "on+seed+buy1+wait+buy2+wait"; stop
again; go "6 after the phone's own copy" "wait"; stop
go "7 no connection" "earn+wait" & sleep 1; adb shell svc wifi disable; adb shell svc data disable; wait; stop
adb shell svc wifi enable; adb shell svc data enable; sleep 5
go "8 the coin page" "coins" 1; shot coins_$K; stop
go "9 the settings" "settings" 1; shot settings_$K; stop
for f in home_$K coins_$K settings_$K; do echo "PICTURE $f.jpg"; base64 -w 0 $f.jpg; echo; echo END; done
