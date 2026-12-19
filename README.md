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



﻿DimTray v4 — инструкция

ЧТО ЭТО
Маленькая программа для Windows 11: значок в трее (рядом с Wi-Fi и громкостью), которым можно быстро менять яркость экрана. Работает на мониторах, где не работает DDC/CI и не требует установки сторонних программ.

КАК ЭТО РАБОТАЕТ
Программа не меняет настоящую подсветку монитора. Поверх экрана она накладывает чёрное полупрозрачное окно, и картинка становится темнее. Клики мыши проходят сквозь это окно, на работу других программ оно не влияет. На OLED-мониторах затемнённые пиксели светятся слабее, поэтому способ подходит хорошо.
Максимальная яркость (100%) — это яркость, заданная в самом мониторе. Программа может только уменьшать яркость относительно неё. Минимум — 10%.

ФАЙЛЫ
DimTray_v4.cs — исходный код программы
build.bat      — скрипт сборки (создаёт DimTray.exe)

СБОРКА И ЗАПУСК
1. Положите DimTray_v4.cs и build.bat в одну папку. Путь к папке лучше без экзотических символов.
2. Запустите build.bat. Он соберёт DimTray.exe встроенным в Windows компилятором, ничего устанавливать не нужно. В конце должно появиться «Done: DimTray.exe».
3. Запустите DimTray.exe. В трее появится значок солнца. Если его не видно, нажмите стрелку «^» рядом с треем и перетащите значок на панель.
