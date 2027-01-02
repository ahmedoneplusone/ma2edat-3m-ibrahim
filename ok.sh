# ok: Unity warns on a PC's processor ("does not match the hardware requirements"): press CONTINUE
ok(){ for i in $(seq 1 12); do timeout 20 adb shell uiautomator dump /sdcard/u.xml > /dev/null 2>&1; B=$(adb shell cat /sdcard/u.xml 2>/dev/null | tr '>' '\n' | grep -i 'text="continue"' | grep -o 'bounds="[^"]*"' | grep -o '[0-9]*' | tr '\n' ' ')
  if [ -n "$B" ]; then set -- $B; adb shell input tap $((($1+$3)/2)) $((($2+$4)/2)); echo "(pressed continue)"; return; fi; adb logcat -d -s Unity:V | grep -q TRIAL && return; sleep 1; done; }
quiet(){ adb shell settings put secure immersive_mode_confirmations confirmed; }
