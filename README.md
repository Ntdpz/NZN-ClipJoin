<div align="center">
  <img src="assets/cover.png" alt="ปก NZN-ClipJoin พร้อมโลโก้นกฮูกและภาพหน้าหลักของแอป" width="100%" />

  <br /><br />

  <h1>NZN-ClipJoin</h1>
  <p><b>รวมคลิป GoPro HERO7 ที่ถูกแบ่งเป็นหลายตอนให้เป็น MP4 ไฟล์เดียวบน Windows</b></p>
  <p><b>ภาษาไทย</b> · <a href="README.en.md" hreflang="en">English</a></p>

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

[คู่มือใช้งาน](docs/usage.md) · [เอกสารฉบับละเอียด](README.th.md) · [สร้างแพ็กเกจจากซอร์สโค้ด](docs/windows-packages.md) · [สัญญาอนุญาตของไลบรารีและเครื่องมือที่ใช้](docs/dependency-licenses.md)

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
