DimTray v4 — Instructions

WHAT IT IS
A small program for Windows 11 that adds an icon to the system tray (next to the Wi-Fi and volume icons), allowing you to quickly adjust screen brightness. It works on monitors that do not support DDC/CI and requires no third-party software installation.

HOW IT WORKS
The program does not alter the monitor's actual backlight. Instead, it overlays a semi-transparent black window across the screen, making the image appear darker. Mouse clicks pass through this overlay, so it does not interfere with the operation of other applications. On OLED monitors, dimmed pixels emit less light, making this method particularly effective.
Maximum brightness (100%) corresponds to the brightness level set on the monitor itself; the program can only reduce brightness relative to that setting. The minimum level is 10%.

FILES
DimTray_v4.cs — The program's source code
build.bat      — A build script (creates DimTray.exe)

BUILDING AND RUNNING
1. Place DimTray_v4.cs and build.bat in the same folder. It is best to ensure the folder path contains no unusual or special characters.
2. Run build.bat. It will compile DimTray.exe using a compiler built into Windows—no additional software installation is required. Once finished, you should see the message "Done: DimTray.exe."
3. Run DimTray.exe. A sun icon will appear in the system tray. If it is not visible, click the "^" arrow near the tray and drag the icon onto the taskbar.

If Windows (SmartScreen) displays a warning about an unknown application, it is because you compiled the file yourself and it is not digitally signed. Click "More info" → "Run anyway." CONTROLS
Left-click the icon to toggle:
• If the screen is dimmed, it resets to 100% brightness. 
• If the brightness is currently at 100%, it switches to the preset value (default is 40%).
Hovering over the icon displays a tooltip with this value, e.g., "DimTray v4: Left-click - 40% / 100%".

Right-click the icon to open the menu:
• DimTray v4 — version number (non-interactive item). 
• Brightness slider... — opens a slider ranging from 10% to 100%. Adjust brightness by dragging the slider or using the mouse wheel (in 5% increments). The slider closes when you click anywhere else. 
• 20%, 40%, 60%, 80% — quick brightness presets. The current setting is marked with a checkmark. 
• 100% (reset) — sets brightness to maximum and disables dimming. 
• Left-click value — choose the brightness level applied when left-clicking (10%–90% in 10% increments). The "Use current brightness" option saves the current setting: adjust the brightness using the slider, then select this option. 
• Launch on Windows startup — enables or disables automatic startup. 
• Exit — closes the program and removes the dimming effect.

SETTINGS
Settings are stored in the current user's registry (HKCU\Software\DimTray), including the last used brightness level and the preset value for the left-click action. These settings persist between sessions. Automatic startup is managed by an entry for DimTray in HKCU\Software\Microsoft\Windows\CurrentVersion\Run. Administrator privileges are not required. UPDATING TO A NEW VERSION
1. Right-click the icon → "Exit".
2. Replace the source file with the new version and run `build.bat`.
3. Launch the new `DimTray.exe`. If autostart was enabled, it will continue to work (as the executable name remains the same). If you have moved the folder, simply disable and re-enable the autostart feature.

UNINSTALLING
Close the program via "Exit" (if autostart was enabled, uncheck the option in the menu first), then delete the folder containing the files. Any remaining registry keys are harmless; if you wish, you can remove `HKCU\Software\DimTray` using `regedit`.

LIMITATIONS
• The actual backlight brightness of the monitor does not change; only the image itself is dimmed. 
• The dimming level applies to all monitors simultaneously. 
• The entire screen is dimmed, including the taskbar. 
• The dimming effect may appear in screenshots and screen recordings, as it is part of the image rendered by Windows. You can temporarily set the level to 100% when taking screenshots. 
• In games or media players using "exclusive" full-screen mode, the dimming will not be visible, as this mode bypasses the standard Windows rendering path. Standard full-screen mode and "borderless window" mode work correctly. In PotPlayer, ensure that exclusive full-screen mode is disabled in the video renderer settings (Preferences → Video → Renderer). 
• Certain Windows system elements (such as the Start menu or quick settings panels) may remain bright, as they are rendered on a layer above standard windows. 
• If the screen resolution changes or a different monitor is connected, the dimming effect will automatically readjust. IF SOMETHING ISN'T WORKING
• The icon has disappeared, but the screen remains dark: open Task Manager (Ctrl+Shift+Esc), find "DimTray," and end the task — the darkening will vanish immediately. 
• The slider opens and then closes right away: please provide the version number (found in the menu) so that this can be fixed. 
• The build fails: send the error message, which will look something like "DimTray_v4.cs(line,column): error CS...". 
• The program won't launch a second time: it is already running; look for the icon in the system tray (only one instance can run at a time).
