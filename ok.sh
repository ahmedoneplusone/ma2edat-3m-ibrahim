# ok: Unity warns on a PC's processor ("does not match the hardware requirements"): press CONTINUE. Only the first start after an install shows it.
ok(){ for i in $(seq 1 8); do adb logcat -d -s Unity:V | grep -q "TRIAL\|boot: runtime" && return; timeout 8 adb shell uiautomator dump /sdcard/u.xml > /dev/null 2>&1; B=$(adb shell cat /sdcard/u.xml 2>/dev/null | tr '>' '\n' | grep -i 'text="continue"' | grep -o 'bounds="[^"]*"' | grep -o '[0-9]*' | tr '\n' ' '); adb shell rm -f /sdcard/u.xml
  if [ -n "$B" ]; then set -- $B; adb shell input tap $((($1+$3)/2)) $((($2+$4)/2)); echo "(pressed continue)"; return; fi; sleep 1; done; }
quiet(){ adb shell settings put secure immersive_mode_confirmations confirmed; }
