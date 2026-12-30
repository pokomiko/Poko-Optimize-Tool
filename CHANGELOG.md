# Changelog

Small changes and fixes raise the last number (1.0.0 to 1.0.1), many new functions raise the middle one (1.0.0 to 1.1.0). The number is shown at the top right of the window.

แก้เล็กน้อยหรือแก้บัคจะเพิ่มเลขท้าย (1.0.0 เป็น 1.0.1) เพิ่มฟังก์ชันหลายอย่างจะเพิ่มเลขกลาง (1.0.0 เป็น 1.1.0) ดูเลขเวอร์ชันได้ที่มุมขวาบนของหน้าต่าง

## 1.1.0 - 2026-12-30

Published as 1.6.13 at first. / ตอนแรกใช้เลข 1.6.13

**What's Changed**

- New: a red box when **VRCFury** would stop the upload or break face tracking. It lists the objects by name: a **Full Controller** with an empty field or a missing file, and the **Blendshape Optimizer** when VRCFury is newer than 1.1499, because it can then delete shapes such as `vrc.v_sil` that tools like **FermataFT** need. Click a name to select the object, hover over it to see what to do.
- New: a yellow note when **d4rkAvatarOptimizer**, **LAC: Avatar Compressor** or **AAO: Avatar Optimizer** is on the avatar. It lists what is left to each of them, and says that the numbers shown are not the final ones.
- New: the window is also available in Traditional Chinese (繁體中文).
- Changed: the buttons are light pastel blue. Buttons that remove something stay red.
- Faster: **Create Clone**, **Optimize outfit**, the benchmark and the upload take much less time. On a test avatar with 12 outfits and the preset High, the first run went from 122 to 71 seconds, and a repeated one from about 45 to 10 seconds.
- Faster: finished textures are kept in the `Library` folder of the project (at most 512 MB) and used again while nothing about them has changed.
- Less memory: large pictures are held one at a time. Repeated work needs about 300 MB at its peak instead of 700 to 1000 MB.
- Improved: what the tool has already found out about your textures is kept when the tool is updated.
- Fixed: the upload stopped with "stopped after ... s" on avatars with a very large FX animator. When the work on the animator takes too much time or memory, only that part is left out now and the upload goes on.
- Fixed: the upload stopped on avatars with **Avatar Pose System** ("targetTransform") or **VirtualLens2** ("VirtualLensOrigin is not found"). Objects of other setup tools now stay as they are, and the report lists them.
- Fixed: things that hang on a bone by a short path (Modular Avatar **Bone Proxy**, VRCFury **Armature Link**) could end up in the wrong place.
- Fixed: when two objects side by side had the same name, the PhysBones of the second one stopped when the first one was hidden.
- Fixed: an object that takes the place of another one with **MA Replace Object** did not always follow the switches of the old object.
- Fixed: a mesh without bones that has a **Bone Proxy** or **World Fixed Object** on it could disappear together with the outfit it was in.
- Fixed: in an animator that mixes layers with and without **Write Defaults**, merging layers could change what a value goes back to.
- Fixed: **Revert** left files in `Generated`.
- Fixed: creating a clone also saved other files of the project that you had changed but not saved yet.
- Fixed: the benchmark always showed 0 for the GPU in Unity 2022.3.
- Fixed: red errors about "Crunch compressed textures" in the Console of Unity 2022.3.
- Fixed: with the tool in Thai, some tone marks and vowels were missing, and some words could stop the window from drawing.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: กล่องสีแดงเมื่อ **VRCFury** จะทำให้อัปโหลดหยุดหรือ Face Tracking เสีย โดยบอกชื่อ object ที่มีปัญหา ได้แก่ **Full Controller** ที่มีช่องว่างหรือไฟล์หาย และ **Blendshape Optimizer** เมื่อใช้ VRCFury ใหม่กว่า 1.1499 เพราะอาจลบ shape เช่น `vrc.v_sil` ที่เครื่องมืออย่าง **FermataFT** ต้องใช้ กดชื่อเพื่อไปที่ object นั้น หรือชี้ค้างไว้เพื่อดูวิธีแก้
- ใหม่: ข้อความสีเหลืองเมื่ออวตารมี **d4rkAvatarOptimizer**, **LAC: Avatar Compressor** หรือ **AAO: Avatar Optimizer** บอกว่าปล่อยส่วนไหนให้ตัวไหนทำ และตัวเลขที่แสดงยังไม่ใช่ค่าที่ถูกต้องทั้งหมด
- ใหม่: ใช้หน้าต่างเป็นภาษาจีนตัวเต็ม (繁體中文) ได้
- ปรับ: ปุ่มเป็นสีฟ้าอ่อนพาสเทล ส่วนปุ่มที่ลบของยังเป็นสีแดง
- เร็วขึ้น: **สร้าง Clone**, **Optimize ชุด**, Benchmark และตอนอัปโหลดใช้เวลาน้อยลงมาก อวตารทดสอบที่มี 12 ชุด Preset High ครั้งแรกลดจาก 122 เหลือ 71 วินาที ครั้งต่อไปลดจากราว 45 เหลือ 10 วินาที
- เร็วขึ้น: Texture ที่ทำเสร็จแล้วจะถูกเก็บไว้ในโฟลเดอร์ `Library` ของโปรเจกต์ (ไม่เกิน 512 MB) และนำมาใช้ซ้ำตราบที่ยังไม่มีอะไรเปลี่ยน
- ใช้แรมน้อยลง: ภาพขนาดใหญ่จะถูกเปิดค้างไว้ทีละภาพ งานรอบที่ทำซ้ำใช้แรมเพิ่มสูงสุดราว 300 MB จากเดิม 700 ถึง 1000 MB
- ปรับปรุง: สิ่งที่ Tool เคยวัดไว้เกี่ยวกับ Texture ของคุณจะไม่หายเมื่ออัปเดต Tool
- แก้: อัปโหลดหยุดพร้อมข้อความ "stopped after ... s" กับอวตารที่มี FX Animator ใหญ่มาก ตอนนี้ถ้างานส่วน Animator ใช้เวลาหรือแรมมากเกินไป Tool จะข้ามเฉพาะส่วนนั้นและอัปโหลดต่อได้
- แก้: อัปโหลดหยุดกับอวตารที่ใช้ **Avatar Pose System** ("targetTransform") หรือ **VirtualLens2** ("VirtualLensOrigin is not found") ตอนนี้ object ของเครื่องมือติดตั้งอื่นจะคงไว้ตามเดิม และมีรายชื่ออยู่ในรายงาน
- แก้: ของที่ยึดกับ bone ด้วย path แบบสั้น (Modular Avatar **Bone Proxy** และ VRCFury **Armature Link**) อาจไปอยู่ผิดตำแหน่ง
- แก้: ถ้ามี object ชื่อเดียวกันสองชิ้นอยู่ข้างกัน PhysBone ของชิ้นที่สองจะหยุดเมื่อซ่อนชิ้นแรก
- แก้: object ที่มาแทนชิ้นอื่นด้วย **MA Replace Object** บางครั้งไม่เปิดปิดตามเมนูของชิ้นเดิม
- แก้: mesh ที่ไม่มี bone และมี **Bone Proxy** หรือ **World Fixed Object** อยู่บนตัวเอง อาจหายไปพร้อมชุดที่มันอยู่
- แก้: ใน animator ที่มีทั้ง layer ที่เปิดและปิด **Write Defaults** การรวม layer อาจทำให้ค่ากลับไปไม่ตรงกับของเดิม
- แก้: กด **Revert** แล้วไฟล์ยังค้างใน `Generated`
- แก้: การสร้าง Clone บันทึกไฟล์อื่นในโปรเจกต์ที่คุณแก้ไว้แต่ยังไม่ได้บันทึกไปด้วย
- แก้: Benchmark แสดง GPU เป็น 0 เสมอใน Unity 2022.3
- แก้: error สีแดงเรื่อง "Crunch compressed textures" ใน Console ของ Unity 2022.3
- แก้: เมื่อใช้ Tool เป็นภาษาไทย วรรณยุกต์และสระบางตัวหายไป และบางคำอาจทำให้หน้าต่างแสดงไม่ครบ

## 1.0.0 - 2026-12-29

First public release. Published as 1.6.4 at first. / รุ่นแรกที่เปิดให้ใช้ทั่วไป ตอนแรกใช้เลข 1.6.4

**What's in it**

- Two ways to use it: **Create Clone Avatar**, or a component with **Apply on Upload**. The original avatar is never changed, and **Revert** takes everything back.
- Presets Low, Medium (Recommend) and High. Every option can also be switched by itself.
- Merges the meshes of an outfit, material slots, equal materials, bones, PhysBones and toggle layers, and removes unused Blendshapes, bones, colliders, objects and FX layers.
- Atlases and smaller textures for lilToon, Poiyomi, NonToon, UTS2, Standard, VRChat Mobile and Unlit. The look is compared before and after, and a merge that looks different is taken back.
- **Outfit** optimizes a single outfit, from the avatar or from a `.prefab` file.
- **Result**, **Benchmark**, **Performance Rank** and **Recommended** show what became lighter.
- Made for Modular Avatar and NDMF. Also works together with VRCFury, d4rkAvatarOptimizer, AAO: Avatar Optimizer, Avatar Compressor and PCSS4VRC.
- Languages: English, 日本語, ไทย, 한국어, 简体中文.

**มีอะไรบ้าง**

- ใช้ได้สองแบบ: **Create Clone Avatar** หรือ Component ที่มี **Apply on Upload** อวตารต้นฉบับไม่ถูกแก้ และกด **Revert** เพื่อย้อนกลับได้ทั้งหมด
- Preset แบบ Low, Medium (Recommend) และ High และเปิดปิดทีละตัวเลือกได้
- รวม Mesh ของชุด, Material Slot, Material ที่เหมือนกัน, Bone, PhysBone และ Toggle Layer และลบ Blendshape, Bone, Collider, Object และ FX Layer ที่ไม่ได้ใช้
- ทำ Atlas และลดขนาด Texture สำหรับ lilToon, Poiyomi, NonToon, UTS2, Standard, VRChat Mobile และ Unlit โดยเทียบหน้าตาก่อนและหลัง ถ้าต่างไปจะยกเลิกการรวมนั้น
- **Outfit** ใช้ Optimize ทีละชุด จากบนอวตารหรือจากไฟล์ `.prefab`
- **Result**, **Benchmark**, **Performance Rank** และ **Recommended** แสดงว่าอะไรเบาลงบ้าง
- ทำมาเพื่อ Modular Avatar และ NDMF ใช้ร่วมกับ VRCFury, d4rkAvatarOptimizer, AAO: Avatar Optimizer, Avatar Compressor และ PCSS4VRC ได้
- ภาษา: English, 日本語, ไทย, 한국어, 简体中文
