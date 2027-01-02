#!/bin/bash
# probe.sh <arguments for Unity>
set -u; export PATH=$ANDROID_HOME/platform-tools:$PATH; P=com.aw.ma2edat3mibrahim.unity
. ./ok.sh; quiet; adb install trial.apk | tail -1; A=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $P | tail -1)
adb logcat -G 16M; adb logcat -c; if [ -n "${1:-}" ]; then adb shell "am start -W -n $A --es maeda home --es unity '$1'"; else adb shell am start -W -n "$A" --es maeda home; fi
ok; for s in 20 40 60 80 100 120; do sleep 20; adb logcat -d -s Unity:V | grep -q "TRIAL end" && { echo "TRIAL end by $s"; break; }; done
adb shell uptime; adb shell top -b -n 1 | head -14
adb exec-out screencap -p > s.png; convert s.png -resize 500x p.jpg
timeout 20 adb root; sleep 3; timeout 40 adb shell debuggerd -b $(adb shell pidof $P) 2>&1 | grep -E 'sysTid|#0[0-9]|#1[0-9]' | cut -c1-170 | head -60
adb logcat -d -b crash | cut -c1-200 | head -60; adb logcat -d -v time | grep -E "Unity   \(|TRIAL|EGL_BAD|F/3mib|Abort message|signal [0-9]|backup" | grep -v "Handle cmd" | cut -c1-260 | head -70
timeout 10 adb shell dumpsys SurfaceFlinger | grep -iE "GLES:|vulkan" | head -4
echo "PICTURE p.jpg"; base64 -w0 p.jpg; echo; echo END
