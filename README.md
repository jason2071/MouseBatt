# MouseBatt

วิดเจ็ตเล็กสำหรับ Windows 11 ที่แสดงเปอร์เซ็นต์แบตของ **KYSONA Mercury SE**, **FURYCUBE G9 Pro** และ **FURYCUBE G13S** บนเดสก์ท็อป พร้อมไอคอนและ tooltip บอกเปอร์เซ็นต์ใน system tray โดยไม่ต้องเปิดโปรแกรมเม้าส์

## ใช้งาน

1. เปิด `dist\MouseBatteryWidget.exe` (หลัง publish) หรือรัน `dotnet run --project MouseBatteryWidget` จากโฟลเดอร์นี้
2. ลากตัววิดเจ็ตไปตำแหน่งที่ต้องการ
3. คลิกขวาที่วิดเจ็ตหรือไอคอน tray เพื่อเลือกเม้าส์ อ่านค่าใหม่ เปิดพร้อม Windows ซ่อน หรือออก เมนู **อยู่บนสุด** ใช้เมื่อต้องการให้วิดเจ็ตลอยทับหน้าต่างอื่น โดยค่าเริ่มต้นปิดไว้
4. หากต้องการเข้าถึงจาก taskbar ตลอด ให้ลากไอคอนจากเมนูไอคอนที่ซ่อนไว้มาไว้ข้างนาฬิกา เอาเม้าส์ชี้ไอคอนเพื่อดูเปอร์เซ็นต์ใน tooltip

โหมด **อัตโนมัติ** จะลองอ่านดองเกิล FURYCUBE (G9 Pro หรือ G13S), ดองเกิล Mercury SE แล้วจึงลอง Bluetooth ตามลำดับ ชื่อรุ่นมาจากไบต์ในแพ็กเก็ตของดองเกิล จึงแยก G9 Pro กับ G13S ได้แม้ใช้ดองเกิลรหัสเดียวกัน หากมีเม้าส์หลายตัวพร้อมกัน ให้เลือกชื่อเม้าส์จากเมนู **เลือกเม้าส์** แอปจำตัวเลือกไว้และอ่านใหม่ทุก 30 วินาที `--%` หมายถึงยังอ่านค่าไม่ได้หรือเม้าส์ไม่พร้อมเชื่อมต่อ

Mercury SE ใช้ดองเกิล USB `A8A5:2255` และ Bluetooth ชื่อ `Mercury SE` ส่วน G9 Pro และ G13S ใช้ดองเกิล USB `1D57:FA60` เหมือนกัน และ Bluetooth ชื่อ `G9 PRO BT1`/`G9 PRO BT2` กับ `G13S BT1`/`G13S BT2`

## Build

### Compact widget and tray numbers

- The tray shows the battery number without `%`; values below 20% use a warning color. `--` means the battery is unavailable.
- Hover over the tray number for the device name, percentage, and connection type. Tray colors follow the Windows taskbar theme independently of widget colors.
- Right-click the tray number for the checked **Show widget** toggle, **Always on top**, or **Appearance...**. Drag the widget by its visible digits; fully transparent areas pass clicks through.
- **Appearance...** adjusts background, text, and shadow opacity independently (`0%` invisible, `100%` solid), plus text and shadow colors. Changes preview immediately. **Apply** saves settings across restarts; **Close** restores the last applied settings and closes Appearance; **Reset** previews defaults until applied.
- Appearance remains available from the tray even when the widget is hidden or completely transparent. Always on top may not appear above exclusive fullscreen games.

The Appearance dialog also offers installed widget fonts and a 12–72 pt font size. The widget resizes to fit the chosen font. Oversized samples are scaled to fit the preview; Apply saves the font and size, and Close restores the last applied values.

Choose **Digital (7-segment)** for slanted digital-display digits. This built-in style needs no font installation and supports the same size, color, shadow, and opacity controls.

Only the top preview is split: **Widget** on the left, **Tray** on the right. Controls retain their single-column layout. **Tray font** selects the tray's typeface independently of **Widget font**, including Digital (7-segment). Tray numbers automatically fit the icon area. Apply / Close / Reset affect both sets of settings; Close restores the last applied values.

Run focused Windows UI/rendering checks (simulated readers; no hardware access):

```powershell
dotnet run --project tests/MouseBatteryWidget.Checks
```

ต้องใช้ .NET 10 SDK สำหรับ build:

```powershell
dotnet publish MouseBatteryWidget\MouseBatteryWidget.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o dist
```

คำสั่ง `--probe <path>` เขียนผลการตรวจแหล่งข้อมูลของเม้าส์ทั้งสองรุ่นลงไฟล์สำหรับวินิจฉัย

## ที่มาของคำสั่งดองเกิล

ไฟล์ `config.xml` ของ KYSONA Space Series Driver 1.2 ที่ติดตั้งในเครื่องระบุ `A8A5:2255` สำหรับโหมด 2.4G คำสั่ง status แบบอ่านอย่างเดียว `00 55 30 A5 2E 2E ...` และตำแหน่งเปอร์เซ็นต์ในคำตอบถูกตรวจจากการรับส่งจริงกับอุปกรณ์เครื่องนี้ แล้วทดลองอ่านโดยไม่เปิดโปรแกรมเดิม ได้ `100%`

ดองเกิล FURYCUBE `1D57:FA60` ส่งสถานะแบตเองบน HID `MI_02&Col03` ทุกประมาณ 2 วินาที แพ็กเก็ตที่ตรวจจากอุปกรณ์จริงคือ `03 C9 40 01 64` สำหรับ G9 Pro และ `03 9F 40 01 5A` สำหรับ G13S โดยไบต์ที่ 1 คือรุ่น (`C9` G9 Pro, `9F` G13S) และไบต์สุดท้ายคือเปอร์เซ็นต์ (ตัวอย่าง `64` คือ 100%, `5A` คือ 90%) แอปเปิดอ่านข้อมูลนี้อย่างเดียว ไม่ส่งคำสั่งไปที่เม้าส์
