#!/bin/bash
set -u; export PATH=$ANDROID_HOME/platform-tools:$PATH; P=com.aw.ma2edat3mibrahim.unity
adb install trial.apk | tail -1; A=$(adb shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER $P | tail -1); echo "activity $A"; adb shell dumpsys package $P | grep -i abi | head -3
adb logcat -c; adb shell am start -W -n "$A" --es maeda home
for s in 20 40 60; do sleep 20; adb exec-out screencap -p > s.png; convert s.png -resize 500x p$s.jpg; echo "at $s pid $(adb shell pidof $P)"; done
adb logcat -d -v brief | grep -E "Unity|AndroidRuntime|DEBUG|ActivityManager.*(maeda|ma2edat)|ActivityTaskManager.*ma2edat|ndk_translation|Vulkan|lowmemory|Killing" | cut -c1-260 | head -150
for s in 20 60; do echo "PICTURE p$s.jpg"; base64 -w0 p$s.jpg; echo; echo END; done
