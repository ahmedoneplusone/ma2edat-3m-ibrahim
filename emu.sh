#!/bin/bash
# boots an Android phone without a window: emu.sh <api> <image kind>
set -u; export PATH=$ANDROID_HOME/platform-tools:$PATH ANDROID_AVD_HOME=$HOME/.android/avd
echo 'KERNEL=="kvm", GROUP="kvm", MODE="0666", OPTIONS+="static_node=kvm"' | sudo tee /etc/udev/rules.d/99-kvm4all.rules > /dev/null; sudo udevadm control --reload-rules; sudo udevadm trigger --name-match=kvm; sleep 1; ls -l /dev/kvm
S=$ANDROID_HOME/cmdline-tools/latest/bin; I="system-images;android-$1;$2;x86_64"; mkdir -p $ANDROID_AVD_HOME
(yes 2>/dev/null | $S/sdkmanager --licenses > /dev/null 2>&1); $S/sdkmanager "platform-tools" "emulator" "$I" 2>&1 | tr '\r' '\n' | grep -v '=' | tail -5
echo no | $S/avdmanager create avd -n phone -k "$I" --force 2>&1 | tail -3
printf 'hw.ramSize=4096\nhw.cpu.ncore=4\ndisk.dataPartition.size=6G\nhw.lcd.width=2400\nhw.lcd.height=1080\nhw.lcd.density=420\nhw.keyboard=yes\n' >> $ANDROID_AVD_HOME/phone.avd/config.ini
$ANDROID_HOME/emulator/emulator -accel-check | tail -2; df -h / | tail -1
# the key must be there before the phone starts, or it refuses this computer
mkdir -p $HOME/.android; [ -f $HOME/.android/adbkey ] || adb keygen $HOME/.android/adbkey; [ -f $HOME/.android/adbkey.pub ] || adb pubkey $HOME/.android/adbkey > $HOME/.android/adbkey.pub; adb start-server
nohup $ANDROID_HOME/emulator/emulator -avd phone -no-window -no-audio -no-boot-anim -no-snapshot -cores 4 -memory 6144 -gpu ${3:-swiftshader_indirect} ${4:-} > emu.log 2>&1 &
for i in $(seq 1 120); do [ "$(timeout 5 adb shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = 1 ] && break; sleep 2; done
tail -15 emu.log; adb devices; timeout 10 adb shell getprop ro.product.cpu.abilist; timeout 10 adb shell getprop ro.build.version.release
timeout 20 adb shell dumpsys package com.google.android.gms | grep -m1 versionName; echo BOOTED
