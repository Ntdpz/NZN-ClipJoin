<div align="center">
  <img src="assets/cover.png" alt="ปก NZN-ClipJoin พร้อมโลโก้นกฮูกและภาพหน้าหลักของแอป" width="100%" />

  <br /><br />

  <h1>NZN-ClipJoin</h1>
  <p><b>รวมคลิป GoPro HERO7 ที่ถูกแบ่งเป็นหลายตอนให้เป็น MP4 ไฟล์เดียวบน Windows</b></p>
  <p><b>ภาษาไทย</b> · <a href="README.md" hreflang="en">English</a></p>

  <p>
    <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases/latest">
      <img src="https://img.shields.io/github/v/release/Ntdpz/NZN-ClipJoin?style=for-the-badge&amp;label=Version&amp;color=ff6b6b" alt="Latest Version" />
    </a>
    <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases">
      <img src="https://img.shields.io/github/downloads/Ntdpz/NZN-ClipJoin/total?style=for-the-badge&amp;label=Downloads&amp;color=1dd1a1" alt="Total Downloads" />
    </a>
    <img src="https://img.shields.io/badge/Free-100%25_Open_Source-48dbfb?style=for-the-badge" alt="Free and open source" />
  </p>

  <br />

  <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases/latest">
    <img src="assets/btn-download-nzn.png" height="80" alt="Download Latest Version" />
  </a>

  <p>
    <sub>กดปุ่มด้านบนเพื่อดาวน์โหลดเวอร์ชันล่าสุดฟรี • <a href="https://github.com/Ntdpz/NZN-ClipJoin/releases">ดูเวอร์ชันเก่าทั้งหมด</a></sub>
  </p>
</div>

---

## 🖥️ ตัวอย่างหน้าตาแอป (Screenshots)

<div align="center">
  <img src="assets/screen-1.png" width="240" alt="หน้าหลักแสดงรายการคลิป GoPro พรีวิว และแถบลำดับตอน" />
  &nbsp;
  <img src="assets/screen-2.png" width="240" alt="หน้าตั้งค่าสำหรับเลือกธีม โฟลเดอร์ FFmpeg และตัวเลือกละแทร็ก" />
  &nbsp;
  <img src="assets/screen-3.png" width="240" alt="หน้าต่างยืนยันการละแทร็ก Timecode และ SOS ก่อนรวมคลิป" />
</div>

---

## ✨ แอปนี้ทำอะไรได้บ้าง? (Features)

* **จัดกลุ่มและเรียงตอนอัตโนมัติ:** อ่านชื่อไฟล์ GoPro แบบ `GH` และ `GX` พร้อมแจ้งตอนที่ขาดหรือซ้ำ
* **พรีวิวก่อนรวม:** เปิดดูคลิปตามลำดับและลองเล่นข้ามรอยต่อระหว่างตอน
* **รวมหลายรายการในคิวเดียว:** ใช้ FFmpeg แบบ Stream Copy เพื่อคงคุณภาพภาพและเสียงเดิม พร้อมแสดงความคืบหน้าและตรวจไฟล์ก่อนบันทึก
* **ใช้งานฟรี 100%:** ดาวน์โหลดและใช้รวมคลิปได้ฟรี การพรีวิวและรวมวิดีโอทำงานบนเครื่องโดยไม่ต้องต่ออินเทอร์เน็ต

---

## 📥 วิธีดาวน์โหลดและติดตั้ง (How to Install)

รองรับ Windows x64 ทั้งสามแพ็กเกจรวม .NET Desktop Runtime, FFmpeg และ FFprobe

1. กดปุ่ม **Download** ด้านบนเพื่อเปิดหน้าเวอร์ชันล่าสุด
2. เปิดหัวข้อ **Assets** ที่ท้ายหน้า
3. ดาวน์โหลด **`NZN-ClipJoin-Setup-win-x64.exe`** แล้วเปิดไฟล์เพื่อติดตั้ง จากนั้นเปิด NZN-ClipJoin จากเมนู Start


| แพ็กเกจอื่น | วิธีเปิด |
| --- | --- |
| [Run EXE](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Run-win-x64.exe) | ดับเบิลคลิกเพื่อเปิด ครั้งแรกแอปจะแตกไฟล์ไว้ในโฟลเดอร์ของผู้ใช้ Windows |
| [Portable ZIP](https://github.com/Ntdpz/NZN-ClipJoin/releases/latest/download/NZN-ClipJoin-Portable-win-x64.zip) | แตก ZIP ทั้งชุดลงในโฟลเดอร์ที่เขียนไฟล์ได้ แล้วเปิด `NZN-ClipJoin.exe` โดยเก็บโฟลเดอร์ `tools` ไว้ข้างแอป |

หากใช้เวอร์ชัน 1.4.0 ขึ้นไป กด **Check for updates** ในหน้าหลักได้เลย รุ่นก่อนหน้านั้นให้ดาวน์โหลดจาก GitHub Releases

## วิธีเริ่มใช้งาน

1. เลือกโฟลเดอร์ที่มีไฟล์ MP4 จาก GoPro โดยตรง เช่น `E:\DCIM\100GOPRO`
2. คลิกภาพย่อเพื่อพรีวิว แล้วติ๊กรายการที่ต้องการรวม
3. เลือกโฟลเดอร์ปลายทางคนละโฟลเดอร์กับต้นทาง แล้วกด **รวมวิดีโอ**

[คู่มือใช้งาน](docs/usage.md) · [สร้างแพ็กเกจจากซอร์สโค้ด](docs/windows-packages.md) · [สัญญาอนุญาตของไลบรารีและเครื่องมือที่ใช้](docs/dependency-licenses.md)

---

<details><summary>คู่มือฉบับละเอียด การแก้ปัญหา และการพัฒนา</summary>

ZIP Portable สำหรับใช้กับ FFmpeg ที่ติดตั้งเอง

ZIP ที่สร้างด้วย `Publish-Portable.ps1` มี .NET Desktop Runtime มาในตัว ตั้งค่า FFmpeg ที่ต้องการใช้ตามขั้นตอนด้านล่าง

1. แตกไฟล์ `NZN-ClipJoin-win-x64.zip` ลงในโฟลเดอร์ที่เขียนไฟล์ได้ เช่น `C:\Apps\NZN-ClipJoin` ไฟล์ ZIP อยู่ที่ `dist/NZN-ClipJoin-win-x64.zip` หลังสร้างแพ็กเกจตามขั้นตอนด้านล่าง
2. เปิด `NZN-ClipJoin.exe`
3. ดาวน์โหลด FFmpeg สำหรับ Windows แล้ววาง `ffmpeg.exe` และ `ffprobe.exe` คู่กันในโฟลเดอร์ `tools` ข้างตัวแอป หรือกดไอคอนตั้งค่ามุมขวาบนแล้วเลือกโฟลเดอร์ `bin` ที่มีทั้งสองไฟล์ จากนั้นกดไอคอนบันทึก จุดสีเขียวข้าง **FFmpeg** หมายถึงแอปพบเครื่องมือแล้ว [ดาวน์โหลด FFmpeg](https://ffmpeg.org/download.html)

ตัวอย่างการวางไฟล์

```text
NZN-ClipJoin/
├── NZN-ClipJoin.exe
├── START-HERE.md
└── tools/
    ├── ffmpeg.exe
    └── ffprobe.exe
```

## วิธีพรีวิวและรวมคลิป

1. ลากโฟลเดอร์คลิป เช่น `E:\DCIM\100GOPRO` มาวางในหน้าต่าง หรือกดไอคอนโฟลเดอร์ข้างช่อง **ต้นทาง** แอปอ่านไฟล์ในโฟลเดอร์ที่เลือกโดยตรง
2. คลิกภาพย่อด้านซ้ายเพื่อเปิดพรีวิวด้านขวา แล้วกดปุ่มเล่น คลิกตอนในแถบภาพเพื่อข้ามไปดูตอนนั้น ขีดบนแถบเวลาคือตำแหน่งรอยต่อ
3. ถ้าต้องการดูช่วงก่อนและหลังรอยต่อ ให้เลือกตอนที่สองเป็นต้นไป แล้วกดไอคอน **เล่นช่วงรอยต่อ** ทางขวาของแถบเวลา
4. ติ๊กรายการที่จะรวม เลือกโฟลเดอร์ปลายทางที่มีอยู่แล้วและคนละที่กับต้นทาง จากนั้นกด **รวมวิดีโอ**
5. เมื่อเสร็จ กดไอคอนเอกสารเพื่อดูผลการรวมหรือไอคอนโฟลเดอร์เปิดเพื่อดูไฟล์ เช่น `GoPro_2833.mp4`

[คู่มือใช้งานฉบับสั้น](docs/usage.md) · [แนวทางออกแบบหน้าจอ](design.md)

## รูปแบบไฟล์และชื่อผลลัพธ์

แอปรองรับชื่อ MP4 แบบ `GH` หรือ `GX` ตามด้วยเลขตอน 2 หลักและรหัสการบันทึก 4 หลัก เช่น `GH012833.MP4` คือคำนำหน้า `GH` ตอนที่ `01` ของการบันทึก `2833` ชื่อไฟล์รองรับทั้งตัวพิมพ์เล็กและตัวพิมพ์ใหญ่ รหัสที่มีศูนย์นำหน้า เช่น `0042` จะคงรูปเดิมในชื่อผลลัพธ์

- แอปจัดกลุ่มตามโฟลเดอร์ คำนำหน้า และรหัสการบันทึก แล้วเรียงตามเลขตอน ตัวอย่าง `GH012833.MP4`, `GH022833.MP4` และ `GH032833.MP4` จะได้ `GoPro_2833.mp4`
- หากคิวเดียวกันมี `GH` และ `GX` ที่ใช้รหัส `2833` ร่วมกัน ชื่อผลลัพธ์จะแยกเป็น `GoPro_GH_2833.mp4` และ `GoPro_GX_2833.mp4`
- การตรวจตอนขาดใช้ช่วงจากตอนแรกถึงตอนสุดท้ายที่พบ ถ้าต้นหรือท้ายหาย ต้องตรวจจากไฟล์บนการ์ดหรือจากระยะเวลาที่คาดไว้
- ชื่ออื่น เช่น `notes.txt` หรือ `GH012833.MOV` จะอยู่ในรายการไฟล์ที่ไม่รองรับ

## แอปเขียนผลลัพธ์อย่างไร

| กรณี | สิ่งที่แอปทำ |
| --- | --- |
| การบันทึกมีตอนเดียว | คัดลอกทั้งไฟล์ แล้วตรวจสตรีม ระยะเวลา และขนาดไฟล์ |
| การบันทึกมีหลายตอน | ใช้ FFprobe ตรวจว่าสตรีมเข้ากัน แล้วให้ FFmpeg ต่อคลิปด้วย Stream Copy |
| มีแทร็ก Timecode (`tmcd`) หรือ SOS (`fdsc`) ในงานหลายตอน | ตามค่าเริ่มต้น แอปถามเมื่อพบครั้งแรก ให้เลือก **รวมโดยละแทร็ก** หรือ **ข้ามรายการที่มีแทร็ก** คำตอบมีผลกับคิวรอบนั้น การอนุญาตอัตโนมัติเป็นตัวเลือกในหน้าตั้งค่า |
| มีข้อมูล GoPro GPMD (`gpmd`) | คัดลอกแทร็กนี้และตรวจจำนวนตัวอย่างเมื่อ FFprobe อ่านจำนวนได้ ถ้าอ่านไม่ได้ แอปแจ้งไว้ในผลการรวม |
| ข้อมูลระดับคอนเทนเนอร์ | งานหลายตอนใช้แท็กจากตอนแรก ข้อมูลเฉพาะกล้องบางรายการอาจเปลี่ยนหรือหายระหว่างเขียน MP4 |
| มีไฟล์ปลายทางชื่อเดียวกัน | ข้ามรายการนั้นแล้วทำรายการถัดไป |
| ยกเลิกระหว่างรวม | หยุดงานที่กำลังเขียนและหยุดคิว ไฟล์ที่บันทึกสำเร็จก่อนหน้านั้นเปิดใช้ได้ตามปกติ |

แอปเขียนวิดีโอลงไฟล์ชั่วคราวในโฟลเดอร์ปลายทาง ใช้ FFprobe ตรวจผล แล้วเปลี่ยนเป็นชื่อจริงเมื่อผ่านการตรวจ รายละเอียดเกี่ยวกับตัวอย่างจาก HERO7 และขอบเขตการทดสอบอยู่ในบันทึกการตรวจสอบ [บันทึกการตรวจสอบ](docs/implementation-plan.md)

## พัฒนาจากซอร์สโค้ด

ใช้ **C# และ .NET 10** โดยหน้าต่างเดสก์ท็อปเขียนด้วย **WPF/XAML** ส่วน FFmpeg และ FFprobe ทำงานเป็นโปรแกรมแยก ชุดทดสอบใช้ xUnit

ติดตั้ง .NET 10 SDK และ Git บน Windows จากนั้นเปิด PowerShell เพื่อโคลนโปรเจกต์ เปลี่ยนพาธ FFmpeg ให้ชี้ไปยังโฟลเดอร์ที่มีทั้ง `ffmpeg.exe` และ `ffprobe.exe` [ดาวน์โหลด .NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

```powershell
git clone https://github.com/Ntdpz/NZN-ClipJoin.git
cd NZN-ClipJoin
$env:NZN_CLIPJOIN_FFMPEG_DIR = 'C:\ffmpeg\bin'
dotnet build NZN-ClipJoin.slnx -c Release
dotnet run --project src/NZN.ClipJoin.App -c Release
```

### การตั้งค่า FFmpeg

แอปเก็บการตั้งค่าไว้ใน `NZN-ClipJoin.settings.json` ข้างไฟล์โปรแกรม ค่านี้ครอบคลุมโฟลเดอร์เครื่องมือ ธีม และตัวเลือกอนุญาตให้ละแทร็ก Timecode/SOS อัตโนมัติ

เมื่อระบุโฟลเดอร์เครื่องมือในหน้าตั้งค่า แอปจะใช้พาธนั้นก่อน `NZN_CLIPJOIN_FFMPEG_DIR` หากว่างทั้งสองค่า แอปจะค้นในโฟลเดอร์ `tools` ข้างโปรแกรม จากนั้นค้นในโฟลเดอร์โปรแกรมและ `PATH` ตามลำดับ ทั้ง `ffmpeg.exe` และ `ffprobe.exe` ต้องอยู่ในโฟลเดอร์เดียวกัน

### โครงสร้างโปรเจกต์

| ส่วน | หน้าที่ |
| --- | --- |
| [App](src/NZN.ClipJoin.App) | หน้าต่าง WPF, `MainViewModel`, พรีวิวบนตัวเล่นของ Windows และการตั้งค่า |
| [Core](src/NZN.ClipJoin.Core) | อ่านชื่อไฟล์ จัดกลุ่ม วางแผนชื่อผลลัพธ์ ควบคุมคิว และคำนวณตำแหน่งบนแถบเวลา |
| [Infrastructure](src/NZN.ClipJoin.Infrastructure) | เรียก FFmpeg และ FFprobe อ่านภาพย่อ ตรวจพื้นที่ปลายทาง เขียนและตรวจไฟล์ผลลัพธ์ |
| [Tests](tests/NZN.ClipJoin.Tests) | เทสต์ชื่อไฟล์ การจัดกลุ่ม แถบเวลา และงานรวมวิดีโอด้วยไฟล์ทดสอบ |
| [scripts](scripts) | สคริปต์สร้างแพ็กเกจ Windows x64 และบิลด์ FFmpeg |

ตัวอย่างเรียกใช้ Core เพื่ออ่านรายการตอนตามลำดับ

```csharp
using System;
using System.IO;
using NZN.ClipJoin.Core;

var files = Directory.EnumerateFiles(@"E:\DCIM\100GOPRO");
GroupingResult result = RecordingGrouper.GroupFiles(files);

foreach (RecordingGroup recording in result.Recordings)
{
    Console.WriteLine($"{recording.Key.Prefix}{recording.Key.RecordingId}: {recording.Chapters.Count} chapters");
}
```

`GroupingResult` ส่งคืนทั้งกลุ่มการบันทึกและรายการ `UnsupportedFiles` ถ้าเรียกใช้ Core โดยตรง ให้ส่งพาธที่ได้จากการอ่านโฟลเดอร์ เพราะ Core แยกตัวพิมพ์เล็กและตัวพิมพ์ใหญ่ในพาธโฟลเดอร์

## รันชุดทดสอบ

```powershell
$env:NZN_CLIPJOIN_FFMPEG_DIR = 'C:\ffmpeg\bin'
dotnet test NZN-ClipJoin.slnx -c Release
```

เทสต์พื้นฐานครอบคลุมการอ่านชื่อไฟล์ การจัดกลุ่ม และตำแหน่งรอยต่อ ส่วนเทสต์วิดีโอใช้ FFmpeg สร้างคลิป H.264 สั้น ๆ ให้ตั้ง `NZN_CLIPJOIN_FFMPEG_DIR` ไปยัง FFmpeg ที่มีตัวเข้ารหัส `libx264` เช่น Gyan Essentials หากหา FFmpeg และ FFprobe ไม่พบ xUnit จะข้ามเทสต์วิดีโอ [FFmpeg สำหรับ Windows](https://ffmpeg.org/download.html)

ชุดชื่อไฟล์ HERO7 มี 20 ชื่อและต้องจัดได้ 5 การบันทึก [ไฟล์ตัวอย่างที่ใช้ทดสอบ](tests/NZN.ClipJoin.Tests/Fixtures/GoProHero7Filenames.txt)

| รหัสการบันทึก | เลขตอนที่พบ | จำนวนไฟล์ |
| --- | --- | ---: |
| 2833 | 01–06 | 6 |
| 2834 | 01 | 1 |
| 2835 | 01–02 | 2 |
| 2836 | 01–07 | 7 |
| 2837 | 01–04 | 4 |

## สร้าง ZIP Portable สำหรับใช้กับ FFmpeg ที่ติดตั้งเอง

ปิดตัวแอปใน `dist/portable-win-x64` ก่อนสร้างแพ็กเกจ เพื่อให้สคริปต์สามารถแทนที่ไฟล์โปรแกรมได้

```powershell
.\scripts\Publish-Portable.ps1
```

หาก `dotnet` ไม่อยู่ใน `PATH` ให้ส่งพาธเต็มไปที่สคริปต์

```powershell
.\scripts\Publish-Portable.ps1 -Dotnet 'C:\dotnet\dotnet.exe'
```

ผลลัพธ์อยู่ที่ `dist/NZN-ClipJoin-win-x64.zip` และ `dist/portable-win-x64/NZN-ClipJoin.exe` ใน ZIP มีไฟล์โปรแกรมพร้อม .NET Runtime คู่มือ `START-HERE.md` และเอกสารสัญญาอนุญาต ผู้ใช้จัดเตรียม FFmpeg และ FFprobe ตามขั้นตอนติดตั้ง

## แก้ปัญหาที่พบบ่อย

| อาการ | วิธีตรวจ |
| --- | --- |
| เลือกโฟลเดอร์แล้วไม่มีคลิปในรายการ | เลือกโฟลเดอร์ที่มีไฟล์ MP4 โดยตรง เช่น `DCIM\100GOPRO` และตรวจว่าชื่อไฟล์ยังอยู่ในรูปแบบ GoPro |
| จุดข้าง FFmpeg ยังไม่เป็นสีเขียว | เปิดตั้งค่าแล้วเลือกโฟลเดอร์ที่มีทั้ง `ffmpeg.exe` และ `ffprobe.exe` กดบันทึก |
| กดรวมวิดีโอไม่ได้ | อ่านข้อความข้างปุ่ม เลือกปลายทางคนละที่กับต้นทาง และติ๊กรายการที่พร้อมรวม |
| คลิปขึ้นว่าให้ตรวจคลิปย่อย | คลิกรายการนั้นเพื่อดูหมายเลขตอนที่ขาดหรือซ้ำเหนือพรีวิว แล้วจัดไฟล์ให้ครบก่อนสแกนอีกครั้ง |
| พรีวิวไม่ขึ้นหรือเล่นไม่ได้ | ลองเปิดไฟล์ต้นฉบับในตัวเล่นของ Windows และตรวจตัวถอดรหัสของไฟล์นั้น งานรวมใช้ FFmpeg และรายงานผลแยกในแอป |
| รวมเสร็จแต่ไม่มีไฟล์ใหม่ | กดไอคอนเอกสารเพื่อดูผลการรวม อาจพบชื่อไฟล์ซ้ำ พื้นที่ไม่พอ หรือคลิปในกลุ่มมีสตรีมต่างกัน |
| ผลลัพธ์ใหญ่เกินขนาดไฟล์ที่รองรับ | ใช้ปลายทางแบบ NTFS หรือ exFAT หากไฟล์ที่รวมจะมีขนาดประมาณ 4 GiB ขึ้นไปและปลายทางเดิมเป็น FAT32 |

## ร่วมพัฒนา

- แจ้งบั๊กหรือเสนอฟีเจอร์ผ่าน [GitHub Issues](https://github.com/Ntdpz/NZN-ClipJoin/issues) หากพบปัญหาตอนรวมวิดีโอหรือเล่นพรีวิว ให้ระบุเวอร์ชันแอป เวอร์ชัน Windows ตัวอย่างชื่อไฟล์ และขั้นตอนที่ทำให้เกิดปัญหา
- หากต้องการส่งโค้ด ให้ fork โปรเจกต์ สร้าง branch และรันชุดทดสอบตามคำสั่งด้านบน จากนั้นเปิด [Pull Request](https://github.com/Ntdpz/NZN-ClipJoin/pulls) พร้อมอธิบายสิ่งที่แก้และวิธีทดสอบ

## สัญญาอนุญาต

ซอร์สโค้ด NZN-ClipJoin ใช้สัญญาอนุญาต MIT แพ็กเกจ Windows มีเอกสารสัญญาอนุญาตของแอปและ .NET Runtime รวมถึงเอกสาร LGPL และซอร์สโค้ดของ FFmpeg ที่มากับแพ็กเกจ [MIT](LICENSE) · [สัญญาอนุญาตของส่วนประกอบ](docs/dependency-licenses.md)

</details>

---

## 💬 แจ้งปัญหา / แนะนำฟีเจอร์ (Feedback)

หากพบปัญหา ให้แนบเวอร์ชันแอป เวอร์ชัน Windows และขั้นตอนที่ทำให้เกิดปัญหา ส่งรายงานหรือเสนอฟีเจอร์ได้ที่ [GitHub Issues](https://github.com/Ntdpz/NZN-ClipJoin/issues)

---

<div align="center">
  <br />
  <a href="https://github.com/Ntdpz">
    <img src="assets/signature-nzn.png" height="65" alt="Created by NZN" />
  </a>
  <p>
    <b>พัฒนาโดย NZN</b><br />
    <sub><a href="https://github.com/Ntdpz?tab=repositories">ดูแอปอื่นๆ ทั้งหมดของ NZN</a> • เผยแพร่แบบ Open Source (<a href="LICENSE">MIT</a>)</sub>
  </p>
</div>
