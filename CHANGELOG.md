# Changelog

Small changes and fixes raise the last number (1.5.0 to 1.5.1), many new functions raise the middle one (1.5.0 to 1.6.0). The number is shown at the top right of the window.

แก้เล็กน้อยหรือแก้บัคจะเพิ่มเลขท้าย (1.5.0 เป็น 1.5.1) เพิ่มฟังก์ชันหลายอย่างจะเพิ่มเลขกลาง (1.5.0 เป็น 1.6.0) ดูเลขเวอร์ชันได้ที่มุมขวาบนของหน้าต่าง

## 1.6.13 - 2026-12-30

**What's Changed**

- Changed: clearer words in the note about other optimizers. It now lists what is left to each of them.

**มีอะไรเปลี่ยนแปลง**

- ปรับ: ข้อความเตือนเรื่องเครื่องมือ Optimize ตัวอื่นอ่านง่ายขึ้น โดยบอกว่าปล่อยส่วนไหนให้ตัวไหนทำ

## 1.6.12 - 2026-12-30

**What's Changed**

- New: a yellow note when **d4rkAvatarOptimizer**, **LAC: Avatar Compressor** or **AAO: Avatar Optimizer** is on the avatar. It says which steps this tool leaves to each of them, and that the numbers shown are not the final ones.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: เตือนสีเหลืองเมื่ออวตารมี **d4rkAvatarOptimizer**, **LAC: Avatar Compressor** หรือ **AAO: Avatar Optimizer** บอกว่า Tool นี้เว้นส่วนไหนไว้ให้ตัวไหน และตัวเลขที่แสดงยังไม่ใช่ค่าที่ถูกต้องทั้งหมด

## 1.6.11 - 2026-12-30

**What's Changed**

- Fixed: with the tool in Thai, some tone marks and vowels were missing, for example in "ที่", "นั้น" and "ปั๊ม".
- Fixed: two Thai words that only differ in these marks could stop the window from drawing.

**มีอะไรเปลี่ยนแปลง**

- แก้: เมื่อใช้ Tool เป็นภาษาไทย วรรณยุกต์และสระบางตัวหายไป เช่นในคำว่า "ที่" "นั้น" และ "ปั๊ม"
- แก้: คำไทยสองคำที่ต่างกันแค่เครื่องหมายเหล่านี้ อาจทำให้หน้าต่างแสดงไม่ครบ

## 1.6.10 - 2026-12-30

**What's Changed**

- Changed: the warnings about VRCFury are now one short box that lists the objects by name. Click a name to select the object, hover over it to see what to do. It only shows when an object has a problem.

**มีอะไรเปลี่ยนแปลง**

- ปรับ: รวมคำเตือนเรื่อง VRCFury เป็นกล่องสั้น ๆ กล่องเดียวที่บอกชื่อ object กดชื่อเพื่อไปที่ object นั้น หรือชี้ค้างไว้เพื่อดูวิธีแก้ และขึ้นเฉพาะเมื่อมี object ที่มีปัญหา

## 1.6.9 - 2026-12-30

**What's Changed**

- New: a red warning when the avatar has the **VRCFury Blendshape Optimizer** and VRCFury is newer than 1.1499. It can then delete shapes that face tracking needs, such as `vrc.v_sil`, and tools like **FermataFT** stop the upload. Remove it, this tool removes unused shapes as well.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: เตือนสีแดงเมื่ออวตารมี **VRCFury Blendshape Optimizer** และใช้ VRCFury ใหม่กว่า 1.1499 เพราะอาจลบ shape ที่ Face Tracking ต้องใช้ เช่น `vrc.v_sil` ทำให้เครื่องมืออย่าง **FermataFT** หยุดการอัปโหลด ให้เอาออก เพราะ Tool นี้ลบ shape ที่ไม่ใช้ให้อยู่แล้ว

## 1.6.8 - 2026-12-30

**What's Changed**

- New: a warning when a **VRCFury Full Controller** has an empty field or a missing file, because VRCFury stops the upload then ("You're missing some files needed for this VRCFury asset"). The window lists the objects and selects them for you, asks before it creates a clone, and the report names them too.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: เตือนเมื่อ **VRCFury Full Controller** มีช่องว่างหรือไฟล์หาย เพราะ VRCFury จะหยุดการอัปโหลด ("You're missing some files needed for this VRCFury asset") หน้าต่างจะบอกว่าเป็น object ไหนและพาไปที่ object นั้น ถามก่อนสร้างโคลน และมีชื่ออยู่ในรายงานด้วย

## 1.6.7 - 2026-12-30

**What's Changed**

- Fixed: the upload stopped with "stopped after ... s" on avatars with a very large FX animator. Copying such an animator took longer and longer the more layers it had. A test animator with 120 layers now needs 0.2 instead of 6.7 seconds.
- Fixed: when the work on the animator takes too much time or memory, that part is now always left out and the upload goes on. Before, the upload could stop because of it.
- Fixed: the upload stopped on avatars with **Avatar Pose System** ("targetTransform") or **VirtualLens2** ("VirtualLensOrigin is not found"), because objects that these tools look for by name were removed or merged. Objects of other setup tools now stay as they are, and the report lists them.

**มีอะไรเปลี่ยนแปลง**

- แก้: อัปโหลดหยุดพร้อมข้อความ "stopped after ... s" กับอวตารที่มี FX Animator ใหญ่มาก เพราะการคัดลอก Animator ยิ่งช้าลงเมื่อมี layer มากขึ้น Animator ทดสอบที่มี 120 layer ลดจาก 6.7 เหลือ 0.2 วินาที
- แก้: ถ้างานส่วน Animator ใช้เวลาหรือแรมมากเกินไป Tool จะข้ามเฉพาะส่วนนั้นเสมอและอัปโหลดต่อได้ จากเดิมที่อาจทำให้อัปโหลดหยุด
- แก้: อัปโหลดหยุดกับอวตารที่ใช้ **Avatar Pose System** ("targetTransform") หรือ **VirtualLens2** ("VirtualLensOrigin is not found") เพราะ object ที่เครื่องมือเหล่านี้ค้นหาด้วยชื่อถูกลบหรือถูกรวมไป ตอนนี้ object ของเครื่องมือติดตั้งอื่นจะคงไว้ตามเดิม และมีรายชื่ออยู่ในรายงาน

## 1.6.6 - 2026-12-30

**What's Changed**

- Faster: finished textures are kept in the `Library` folder of the project (at most 512 MB) and used again while nothing about them has changed. On a test avatar with 12 outfits and the preset High, repeated work went from about 24 to 10 seconds. The first run still has to do everything once.
- Less memory: the same repeated work needs about 300 MB at its peak instead of 700 to 1000 MB.
- Fixed: things that hang on a bone by a short path (Modular Avatar **Bone Proxy**, VRCFury **Armature Link**) could end up in the wrong place, because the bone was thought to be unused.
- Fixed: when two objects side by side had the same name, the PhysBones of the second one stopped when the first one was hidden.
- Fixed: an object that takes the place of another one with **MA Replace Object** did not always follow the switches of the old object any more.
- Fixed: a mesh without bones that has a **Bone Proxy** or **World Fixed Object** on it could disappear together with the outfit it was in.
- Fixed: in an animator that mixes layers with and without **Write Defaults**, merging layers could change what a value goes back to.

**มีอะไรเปลี่ยนแปลง**

- เร็วขึ้น: Texture ที่ทำเสร็จแล้วจะถูกเก็บไว้ในโฟลเดอร์ `Library` ของโปรเจกต์ (ไม่เกิน 512 MB) และนำมาใช้ซ้ำตราบที่ยังไม่มีอะไรเปลี่ยน อวตารทดสอบที่มี 12 ชุด Preset High งานรอบที่ทำซ้ำลดจากราว 24 เหลือ 10 วินาที ส่วนครั้งแรกยังต้องทำทั้งหมดหนึ่งรอบ
- ใช้แรมน้อยลง: งานรอบที่ทำซ้ำแบบเดียวกันใช้แรมเพิ่มสูงสุดราว 300 MB จากเดิม 700 ถึง 1000 MB
- แก้: ของที่ยึดกับ bone ด้วย path แบบสั้น (Modular Avatar **Bone Proxy** และ VRCFury **Armature Link**) อาจไปอยู่ผิดตำแหน่ง เพราะ Tool เข้าใจว่า bone นั้นไม่มีใครใช้
- แก้: ถ้ามี object ชื่อเดียวกันสองชิ้นอยู่ข้างกัน PhysBone ของชิ้นที่สองจะหยุดเมื่อซ่อนชิ้นแรก
- แก้: object ที่มาแทนชิ้นอื่นด้วย **MA Replace Object** บางครั้งไม่เปิดปิดตามเมนูของชิ้นเดิม
- แก้: mesh ที่ไม่มี bone และมี **Bone Proxy** หรือ **World Fixed Object** อยู่บนตัวเอง อาจหายไปพร้อมชุดที่มันอยู่
- แก้: ใน animator ที่มีทั้ง layer ที่เปิดและปิด **Write Defaults** การรวม layer อาจทำให้ค่ากลับไปไม่ตรงกับของเดิม

## 1.6.5 - 2026-12-30

**What's Changed**

- Faster: **Create Clone**, **Optimize outfit**, the benchmark and the upload take much less time. On a test avatar with 12 outfits and the preset High, the first run went from 122 to 71 seconds, and a repeated one from about 45 to 24 seconds. The result is exactly the same.
- Less memory: large pictures are held one at a time, and what is not needed any more is given back earlier.
- Improved: what the tool has already found out about your textures is kept when the tool is updated, and textures made during the optimization are recognized the next time.
- Fixed: **Revert** left files in `Generated`, because the hidden preview of NDMF still counted as a user of them.
- Fixed: the benchmark always showed 0 for the GPU in Unity 2022.3. In every version it now reads both avatars in every frame.
- Fixed: red errors about "Crunch compressed textures" in the Console of Unity 2022.3. They had no effect on the result.
- Fixed: creating a clone also saved other files of the project that you had changed but not saved yet. Now only the files of the clone are written.

**มีอะไรเปลี่ยนแปลง**

- เร็วขึ้น: **สร้าง Clone**, **Optimize ชุด**, Benchmark และตอนอัปโหลดใช้เวลาน้อยลงมาก อวตารทดสอบที่มี 12 ชุด Preset High ครั้งแรกลดจาก 122 เหลือ 71 วินาที ครั้งต่อไปลดจากราว 45 เหลือ 24 วินาที และผลลัพธ์เหมือนเดิมทุกอย่าง
- ใช้แรมน้อยลง: ภาพขนาดใหญ่จะถูกเปิดค้างไว้ทีละภาพ และคืนแรมส่วนที่ไม่ใช้แล้วเร็วขึ้น
- ปรับปรุง: สิ่งที่ Tool เคยวัดไว้เกี่ยวกับ Texture ของคุณจะไม่หายเมื่ออัปเดต Tool และ Texture ที่สร้างระหว่าง Optimize จะถูกจำได้ในครั้งต่อไป
- แก้: กด **Revert** แล้วไฟล์ยังค้างใน `Generated` เพราะภาพ Preview ที่ซ่อนอยู่ของ NDMF ยังถูกนับว่าใช้ไฟล์อยู่
- แก้: Benchmark แสดง GPU เป็น 0 เสมอใน Unity 2022.3 และตอนนี้ทุกเวอร์ชันจะอ่านค่าของทั้งสองอวตารทุกเฟรม
- แก้: error สีแดงเรื่อง "Crunch compressed textures" ใน Console ของ Unity 2022.3 ซึ่งไม่มีผลกับผลลัพธ์
- แก้: การสร้าง Clone บันทึกไฟล์อื่นในโปรเจกต์ที่คุณแก้ไว้แต่ยังไม่ได้บันทึกไปด้วย ตอนนี้จะเขียนเฉพาะไฟล์ของ Clone

## 1.6.4 - 2026-12-29

**What's Changed**

- Fixed: optimizing a large avatar could fill the memory of the computer until Unity crashed, above all the first time and with the presets High and Medium. Unity kept every picture the tool compared until the whole optimization was over. The tool now gives that memory back right away. The result is exactly the same.

**มีอะไรเปลี่ยนแปลง**

- แก้: การ Optimize อวตารขนาดใหญ่อาจใช้แรมจนเต็มเครื่องแล้ว Unity crash โดยเฉพาะครั้งแรก และเมื่อใช้ Preset High หรือ Medium สาเหตุคือ Unity เก็บภาพทุกภาพที่ Tool ใช้เทียบไว้จนกว่าจะ Optimize เสร็จทั้งหมด ตอนนี้ Tool คืนแรมให้ทันที และผลลัพธ์เหมือนเดิมทุกอย่าง

## 1.6.3 - 2026-12-29

**What's Changed**

- Fixed: mirrored parts (an object with a negative scale, often the left or right one of a pair such as hair clips or earrings) were turned inside out when they were merged with other meshes.
- Fixed: stretched parts without bones were lit slightly differently after merging. Parts without bones that have no normals are not merged any more.
- Fixed: **Revert** did not mark the scene as changed. If the scene was closed without saving, the copy could come back with its files missing.
- Fixed: files stayed in `Generated` after Undo, after deleting a copy by hand, or after reverting an outfit before the clone of the avatar. The tool now shows unused folders with a **Clean up** button, which moves them to the recycle bin after asking.
- Fixed: **Revert** keeps files that a prefab, another scene or another copy still uses.
- Fixed: copies made in Prefab Mode are found again, so they can be reverted. The top object of an open prefab is refused with a message, because its copy would not be saved.
- Fixed: the check of the look before and after drew mirrored, stretched and skewed parts differently from Unity, so it could judge them wrongly.

**มีอะไรเปลี่ยนแปลง**

- แก้: ชิ้นส่วนที่กลับด้าน (Object ที่ Scale ติดลบ มักเป็นข้างซ้ายหรือขวาของของคู่ เช่น กิ๊บหรือต่างหู) ผิวพลิกด้านในออกนอกเมื่อถูกรวมกับ Mesh อื่น
- แก้: ชิ้นส่วนที่ไม่มี Bone และถูกยืดไม่เท่ากันทุกด้าน แสงเงาเพี้ยนเล็กน้อยหลังรวม Mesh ส่วนชิ้นที่ไม่มี Bone และไม่มี Normal จะไม่ถูกรวมแล้ว
- แก้: กด **Revert** แล้วฉากไม่ถูกนับว่ามีการแก้ไข ถ้าปิดฉากโดยไม่บันทึก สำเนาอาจกลับมาแบบไฟล์หาย
- แก้: ไฟล์ค้างใน `Generated` หลังกด Undo, ลบสำเนาเอง หรือ Revert ชุดก่อนโคลนของอวตาร ตอนนี้ Tool จะแสดงโฟลเดอร์ที่ไม่ได้ใช้พร้อมปุ่ม **ลบทิ้ง** ซึ่งจะถามก่อนแล้วย้ายไปถังขยะ
- แก้: **Revert** จะเก็บไฟล์ไว้ถ้า Prefab, ฉากอื่น หรือสำเนาอื่นยังใช้อยู่
- แก้: หาสำเนาที่สร้างใน Prefab Mode เจอแล้ว จึง Revert ได้ ส่วน Object บนสุดของ Prefab ที่เปิดอยู่ Tool จะไม่สร้างให้และแจ้งเหตุผล เพราะสำเนาจะไม่ถูกบันทึก
- แก้: ตัวตรวจภาพก่อนและหลังวาดชิ้นส่วนที่กลับด้าน ถูกยืด หรือเบี้ยว ไม่ตรงกับที่ Unity วาดจริง จึงอาจตัดสินผิด

## 1.6.2 - 2026-12-29

**What's Changed**

- New: every card can be folded with a click on its title, like **Outfit**. A folded card still shows the most important thing, such as the chosen preset, and the tool remembers what is folded.
- Changed: new order from top to bottom: **Avatar**, its **Preset**, **How to use it** with the buttons for the whole avatar, then **Outfit**.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: กดที่หัวข้อเพื่อย่อหรือขยายได้ทุกการ์ด เหมือนการ์ด **ชุด** ตอนย่อยังเห็นข้อมูลสำคัญ เช่น Preset ที่เลือก และ Tool จะจำไว้ว่าย่ออันไหนอยู่
- เปลี่ยน: เรียงลำดับใหม่จากบนลงล่าง คือ **Avatar**, **Preset** ของอวตาร, **เลือกวิธีใช้** พร้อมปุ่มของทั้งอวตาร แล้วตามด้วย **ชุด**

## 1.6.1 - 2026-12-29

**What's Changed**

- New: outfits have their own preset (Low, Medium, High) in the **Outfit** card. Choosing one no longer changes the settings of the avatar, and the tool remembers it.
- Changed: the preset and the switches of "What to optimize" are for the whole avatar only. Excluded objects and textures still count for outfits too.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: ชุดมี Preset ของตัวเอง (Low, Medium, High) อยู่ในการ์ด **ชุด** เลือกแล้วไม่กระทบการตั้งค่าของอวตาร และ Tool จะจำค่าไว้ให้
- เปลี่ยน: Preset และสวิตช์ใน "What to optimize" มีผลกับทั้งอวตารเท่านั้น ส่วน Object และ Texture ที่ยกเว้นยังมีผลกับชุดด้วย

## 1.6.0 - 2026-12-29

**What's Changed**

- New: the card **Outfit** below the avatar optimizes one outfit at a time. Choose an outfit of the avatar or put in a `.prefab` file. The tool makes a copy named `Name (Optimized)` beside the original. The original outfit and the `.prefab` file are not changed.
- New: the card shows the meshes, material slots, textures, bones, PhysBones and Blendshapes of the outfit before and after, and lists everything that was done.
- New: buttons to select the copy, show its files, hide the original and Revert. With several optimized outfits, a list shows all of them.
- Menus and animations of the outfit work with the copy once the original is deleted and the copy has its name.
- An optimized outfit does not have its textures made smaller a second time during the upload or in a clone of the whole avatar.
- Changed: this changelog has every version in English and Thai.
- Fixed: on outfits with missing bones, the size of textures and the look before and after were judged at random places.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: การ์ด **ชุด** ใต้เมนู Avatar ใช้ Optimize ทีละชุด เลือกชุดจากอวตารหรือใส่ไฟล์ `.prefab` ได้เลย Tool จะสร้างสำเนาชื่อ `ชื่อชุด (Optimized)` ไว้ข้างชุดเดิม โดยไม่เปลี่ยนชุดเดิมและไฟล์ `.prefab`
- ใหม่: การ์ดนี้แสดง Mesh, Material Slot, Texture, Bone, PhysBone และ Blendshape ของชุด ทั้งก่อนและหลัง Optimize พร้อมรายการทุกอย่างที่ทำไป
- ใหม่: ปุ่มเลือกสำเนา ดูไฟล์ ซ่อนชุดเดิม และ Revert ถ้า Optimize ไว้หลายชุด จะมีรายการรวมให้กดเลือก
- เมนูและ Animation ของชุดยังใช้ได้กับสำเนา เมื่อลบชุดเดิมแล้วเปลี่ยนชื่อสำเนาเป็นชื่อเดิม
- ชุดที่ Optimize แล้วจะไม่ถูกลดขนาด Texture ซ้ำตอนอัปโหลดหรือตอนสร้างโคลนของทั้งอวตาร
- เปลี่ยน: Changelog เขียนเป็นภาษาอังกฤษและภาษาไทยทุกเวอร์ชัน
- แก้บัค: ชุดที่มี Bone หายไป เคยถูกประเมินขนาด Texture และเทียบหน้าตาก่อนหลังจากตำแหน่งที่ไม่ถูกต้อง

## 1.5.4 - 2026-12-29

**What's Changed**

- Changed: the Benchmark no longer opens the NDMF Console when other tools only have warnings about the avatar. It still opens for an error. Uploads and Manual Bake show warnings as before.

**มีอะไรเปลี่ยนแปลง**

- เปลี่ยน: Benchmark ไม่เปิด NDMF Console แล้ว ถ้า Tool อื่นมีแค่คำเตือนเกี่ยวกับอวตาร แต่ยังเปิดเมื่อมี error ส่วนตอนอัปโหลดและ Manual Bake ยังแสดงคำเตือนเหมือนเดิม

## 1.5.3 - 2026-12-29

**What's Changed**

- Changed: "Limits" is called "Recommended" now, in the words of each language. The 256 PhysBones that VRCSDK allows are still called a limit, because it does not build an avatar with more.
- Changed: "Excluded objects and textures" stands above "What to optimize".

**มีอะไรเปลี่ยนแปลง**

- เปลี่ยน: คำว่า "Limits" เป็น "Recommended" ตามคำของแต่ละภาษา ภาษาไทยใช้ "ค่าที่แนะนำ" ส่วน PhysBones 256 ตัวยังเรียกว่าขีดจำกัด เพราะถ้าเกิน VRCSDK จะไม่ยอม Build
- เปลี่ยน: ย้าย "Excluded objects and textures" ไปอยู่เหนือ "What to optimize"

## 1.5.2 - 2026-12-29

**What's Changed**

- New: the **Benchmark** has two fields, one for the avatar before optimizing and one for the optimized avatar, and compares the two. The fields start with the current avatar and its newest clone, and any other avatar can be put in. With the second field empty it works as before.
- New: the benchmark names the two avatars it compared and lists how many meshes, materials, PhysBones and so on both have after the build.
- New: a note when an avatar has d4rkAvatarOptimizer, which only works in a real upload, and when NDMF reported a problem during the benchmark.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: **Benchmark** มีช่องใส่อวตารสองช่อง คือตัวก่อน Optimize และตัวที่ Optimize แล้ว เพื่อเทียบกัน ตอนเปิดจะใส่อวตารปัจจุบันกับโคลนล่าสุดให้ก่อน และเปลี่ยนเป็นตัวอื่นได้ ถ้าช่องที่สองว่างจะทำงานแบบเดิม
- ใหม่: Benchmark บอกชื่ออวตารสองตัวที่เทียบ และจำนวน Mesh, Material, PhysBone และอื่นๆ ของทั้งคู่หลัง Build
- ใหม่: มีข้อความบอกเมื่ออวตารใช้ d4rkAvatarOptimizer ซึ่งทำงานเฉพาะตอนอัปโหลดจริง และเมื่อ NDMF พบปัญหาระหว่าง Benchmark

## 1.5.1 - 2026-12-29

**What's Changed**

- New: the avatar shows its **Performance Rank** with the symbols of VRChat (Excellent, Good, Medium, Poor, Very Poor), and how many categories have each rank. A list shows every category with its number and its limit. The VRChat SDK counts, so it is the same as in its Build panel.
- The numbers and the limit bars of the avatar carry the symbol of their rank too.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: แสดง **Performance Rank** ของอวตารด้วยสัญลักษณ์ของ VRChat (Excellent, Good, Medium, Poor, Very Poor) และจำนวนหมวดในแต่ละระดับ พร้อมรายการทุกหมวดกับค่าและเกณฑ์ ตัวเลขนับโดย VRChat SDK จึงตรงกับหน้า Build
- ตัวเลขและแถบของอวตารมีสัญลักษณ์ Rank กำกับด้วย

## 1.5.0 - 2026-12-29

**What's Changed**

- New: **Benchmark** measures the CPU, the GPU and the texture memory of the avatar before and after optimizing. Less is green, more is red, and a difference that is too small to be sure keeps the normal color.
- New: bars show how close textures, PhysBones and polygons are to their limits: green up to 90 %, yellow above 90 %, red over the limit.
- Changed: when something in the result became more, its number is red now instead of orange.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: **Benchmark** วัด CPU, GPU และ Texture Memory ของอวตารก่อนและหลัง Optimize ลดลงเป็นสีเขียว เพิ่มขึ้นเป็นสีแดง ถ้าต่างกันน้อยจนไม่แน่ใจจะคงสีเดิม
- ใหม่: แถบแสดงว่า Texture, PhysBone และ Polygon ใกล้เต็มแค่ไหน ไม่เกิน 90 % สีเขียว เกิน 90 % สีเหลือง เกินเกณฑ์สีแดง
- เปลี่ยน: ตัวเลขในผลลัพธ์ที่เพิ่มขึ้นเป็นสีแดงแทนสีส้ม

## 1.4.0 - 2026-12-29

**What's Changed**

- New: a second pass over the meshes during the upload, when Modular Avatar and VRCFury are done. Hair, ears, tail and face become one mesh where nothing switches them separately.
- New: unused Blendshapes of the face are removed too. Expressions, speech, blinking, face tracking, MMD names and everything a menu or component uses stay.
- New: Blendshapes that always move in the same proportion become one. Before, they had to move exactly the same.
- New: meshes no longer keep bones in their list that no vertex uses.
- New: animations for things that are no longer on the avatar, and FX parameters that nothing reads, are removed.
- More toggle layers can be joined: ones that read VRChat's own switches (Seated, AFK, Earmuffs and others) or PhysBone grabs, and ones whose parameter is copied from another switch.
- PhysBone colliders that no PhysBone uses are removed even when an animation moves them. Global colliders stay.
- Parameters that face tracking or another component knows by name are always kept.
- Fixed: animations left over in the Animator of the avatar, which VRChat does not play, kept Blendshapes and layers alive.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: รวม Mesh อีกรอบตอนอัปโหลด หลัง Modular Avatar และ VRCFury ทำงานเสร็จ ผม หู หาง และหน้าจะรวมเป็น Mesh เดียวถ้าไม่มีอะไรเปิดปิดแยกกัน
- ใหม่: ลบ Blendshape ของหน้าที่ไม่ได้ใช้ด้วย แต่เก็บสีหน้า การพูด การกะพริบตา Face Tracking ชื่อแบบ MMD และทุกอย่างที่เมนูหรือ Component ใช้
- ใหม่: Blendshape ที่ขยับในสัดส่วนเดียวกันเสมอจะรวมเป็นอันเดียว จากเดิมที่ต้องขยับเท่ากันพอดี
- ใหม่: Mesh ไม่เก็บ Bone ที่ไม่มีจุดไหนใช้ไว้ในรายการแล้ว
- ใหม่: ลบ Animation ของสิ่งที่ไม่มีในอวตารแล้ว และ FX Parameter ที่ไม่มีอะไรอ่าน
- รวม Layer เปิดปิดได้มากขึ้น ทั้งแบบที่อ่านค่าของ VRChat เอง (Seated, AFK, Earmuffs และอื่นๆ) การจับ PhysBone และ Parameter ที่คัดลอกมาจากสวิตช์อื่น
- ลบ PhysBone Collider ที่ไม่มี PhysBone ไหนใช้ แม้มี Animation ขยับมันอยู่ แต่เก็บ Global Collider ไว้
- เก็บ Parameter ที่ Face Tracking หรือ Component อื่นเรียกใช้ด้วยชื่อไว้เสมอ
- แก้บัค: Animation ที่ค้างใน Animator ของอวตาร ซึ่ง VRChat ไม่เล่น เคยทำให้ลบ Blendshape และ Layer ไม่ได้

## 1.3.0 - 2026-12-29

**What's Changed**

- New: textures of **UTS2**, **Standard** (also Specular setup and Autodesk Interactive), **VRChat Mobile** (Toon Standard, Standard Lite, MatCap Lit and the others) and **Unlit** are understood. They can share an Atlas and get smaller like the ones of lilToon, Poiyomi and NonToon.
- New: a matcap or mask that a material always shows blurred is saved the way it is seen. It looks the same and often needs only a small part of the memory.
- An Atlas is only made when it needs no more memory than the textures it replaces.
- Better quality: normal maps, smoothness maps and masks stay finer where a sharp light, a hard shadow or a matcap makes small differences visible.
- Better quality: small textures keep their exact lines and colors when they lie on a larger Atlas.
- Better quality: the edges of cutout materials stay where they were, to about one pixel up close.
- Better quality: fur, outlines and hard drawn shine keep the detail that shows. **Medium** and **High** need a little more texture memory than in 1.2.0 for that, because some sizes were visibly less sharp from 30 cm away.
- Normal maps are judged by the light, shadow, rim light, shine and matcap that make them visible on this material. Weak ones get smaller, ones with a sharp shine stay as they are.
- Masks of which only one channel is used are saved with one channel, which needs half the memory and is closer to the original.
- Faster: what was found out about a texture is kept in the Library folder, so the next upload of the same avatar takes much less time.
- New icon, and friendly round fonts for every language: Mitr (English, Thai), M PLUS Rounded 1c (Japanese), Jua (Korean) and ZCOOL KuaiLe (Chinese).
- Fixed: textures that only exist in the scene could be lost in a clone, so objects became white.
- Fixed: a changed material could lose switches of its shader and then looked different.
- Fixed: thin lines at the border of a texture could appear after its neighbour had changed.
- Fixed: emission masks of lilToon could be made smaller at the wrong place.
- Fixed: a texture with a blur setting could become larger than it was.
- Fixed: a matcap with its own normal map could lose detail.
- Fixed: an error in the console when the window was made wider or narrower.
- Fixed: thin lines, such as the stripes of a sailor collar, could get blurry on a large texture.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: รองรับ Texture ของ **UTS2**, **Standard** (รวม Specular setup และ Autodesk Interactive), **VRChat Mobile** (Toon Standard, Standard Lite, MatCap Lit และอื่นๆ) และ **Unlit** ใช้ Atlas ร่วมกันและลดขนาดได้เหมือน lilToon, Poiyomi และ NonToon
- ใหม่: Matcap หรือ Mask ที่ Material แสดงแบบเบลอเสมอ จะถูกบันทึกตามที่มองเห็นจริง หน้าตาเหมือนเดิมแต่มักใช้หน่วยความจำน้อยลงมาก
- สร้าง Atlas เฉพาะเมื่อไม่ใช้หน่วยความจำมากกว่า Texture เดิม
- คุณภาพดีขึ้น: Normal Map, Smoothness Map และ Mask ละเอียดกว่าเดิมในจุดที่แสง เงา หรือ Matcap ทำให้เห็นความต่าง
- คุณภาพดีขึ้น: Texture เล็กคงเส้นและสีเดิมเมื่ออยู่บน Atlas ที่ใหญ่กว่า
- คุณภาพดีขึ้น: ขอบของ Material แบบ Cutout อยู่ที่เดิม คลาดไม่เกินราว 1 พิกเซลเมื่อมองใกล้
- คุณภาพดีขึ้น: ขน เส้นขอบ และเงาสะท้อนที่วาดคมเก็บรายละเอียดที่มองเห็นไว้ **Medium** และ **High** จึงใช้ Texture Memory มากกว่า 1.2.0 เล็กน้อย เพราะบางขนาดเคยเห็นว่าไม่คมจากระยะ 30 ซม.
- ประเมิน Normal Map จากแสง เงา Rim Light ความเงา และ Matcap ของ Material นั้น อันที่เห็นผลน้อยจะเล็กลง อันที่เงาคมจะคงเดิม
- Mask ที่ใช้แค่ช่องสีเดียวบันทึกเป็นช่องเดียว ใช้หน่วยความจำครึ่งเดียวและใกล้ต้นฉบับกว่า
- เร็วขึ้น: เก็บผลการตรวจ Texture ไว้ในโฟลเดอร์ Library การอัปโหลดอวตารเดิมครั้งต่อไปจึงเร็วขึ้นมาก
- ไอคอนใหม่ และฟอนต์ทรงมนทุกภาษา: Mitr (อังกฤษ ไทย), M PLUS Rounded 1c (ญี่ปุ่น), Jua (เกาหลี) และ ZCOOL KuaiLe (จีน)
- แก้บัค: Texture ที่มีอยู่แค่ในฉากอาจหายไปในโคลน ทำให้วัตถุเป็นสีขาว
- แก้บัค: Material ที่ถูกแก้อาจเสียสวิตช์ของ Shader แล้วหน้าตาเปลี่ยน
- แก้บัค: อาจมีเส้นบางๆ ที่ขอบ Texture หลังส่วนข้างๆ เปลี่ยน
- แก้บัค: Emission Mask ของ lilToon อาจถูกลดขนาดผิดตำแหน่ง
- แก้บัค: Texture ที่ตั้งค่าเบลออาจใหญ่กว่าเดิม
- แก้บัค: Matcap ที่มี Normal Map ของตัวเองอาจเสียรายละเอียด
- แก้บัค: error ใน Console ตอนปรับความกว้างหน้าต่าง
- แก้บัค: เส้นบาง เช่น แถบบนปกกะลาสี อาจเบลอบน Texture ขนาดใหญ่

## 1.2.0 - 2026-12-29

**What's Changed**

- New: with **Apply on Upload**, VRCSDK counts the PhysBones that will be left after optimizing, not the ones in the scene. An avatar with more than 256 PhysBones can be built when few enough are left. They are counted again during the build, and the upload stops with a clear message if there are still too many. The window shows the number VRCSDK will see.
- New: works with **NDMF Manual Bake**, and problems are shown in the NDMF Console.
- New: **Also optimize in Play Mode** (off, because Play Mode then starts later).
- Better quality: textures that change are made from the image files (PNG, JPG) and not from the already compressed texture. The result is often closer to the artist's picture than the avatar was before optimizing.
- Better quality: normal maps below matcaps and reflections stay finer, because shine shows the smallest dents.
- **High** is as sharp as Medium now. **Compact** is still there as a setting, but no preset uses it.
- Textures that would save next to nothing are left alone.
- When one material does not fit on an Atlas, only this one is left out and not the whole Atlas.
- New icon with cat ears, and the font Mitr for Thai.
- MIT License by pokomiko, with credits to the projects this tool has learned from.
- A clone that is made again replaces the old one only when the new one is finished.
- A preset that was chosen in an older version now means the same as in this version.
- Fixed: colors of neighbouring parts could shine through at the border of a part on an Atlas.
- Fixed: PhysBones inside the chain of another PhysBone could swing differently after merging.
- Fixed: objects that another tool finds by their path could get lost when PhysBones were merged.
- Fixed: HDR textures, textures without mipmaps and meshes with missing bones are handled correctly.
- Fixed: the report listed material slots of merges that had been taken back.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: เมื่อใช้ **Apply on Upload** VRCSDK จะนับ PhysBone ที่เหลือหลัง Optimize แทนจำนวนในฉาก อวตารที่มีเกิน 256 ตัวจึง Build ได้ถ้าเหลือน้อยพอ ระหว่าง Build จะนับซ้ำ และหยุดอัปโหลดพร้อมข้อความชัดเจนถ้ายังเกิน หน้าต่างแสดงจำนวนที่ VRCSDK จะเห็น
- ใหม่: ใช้กับ **NDMF Manual Bake** ได้ และแสดงปัญหาใน NDMF Console
- ใหม่: **Optimize ใน Play Mode ด้วย** (ปิดไว้ เพราะทำให้เข้า Play Mode ช้าลง)
- คุณภาพดีขึ้น: Texture ที่เปลี่ยนสร้างจากไฟล์ภาพต้นฉบับ (PNG, JPG) ไม่ใช่จาก Texture ที่บีบอัดแล้ว ผลที่ได้จึงมักใกล้ภาพของผู้วาดกว่าก่อน Optimize
- คุณภาพดีขึ้น: Normal Map ใต้ Matcap และ Reflection ละเอียดกว่าเดิม เพราะความเงาทำให้เห็นรอยเล็กที่สุด
- **High** คมเท่า Medium แล้ว ส่วน **Compact** ยังเปิดเองได้ แต่ไม่มี Preset ไหนใช้
- ไม่แตะ Texture ที่ลดแล้วแทบไม่ได้อะไร
- เมื่อมี Material หนึ่งลง Atlas ไม่ได้ จะเว้นแค่อันนั้น ไม่ทิ้งทั้ง Atlas
- ไอคอนใหม่มีหูแมว และฟอนต์ Mitr สำหรับภาษาไทย
- MIT License โดย pokomiko พร้อมเครดิตโปรเจกต์ที่ Tool นี้ได้เรียนรู้มา
- เมื่อสร้างโคลนใหม่ โคลนเก่าจะถูกแทนที่หลังตัวใหม่เสร็จแล้วเท่านั้น
- Preset ที่เลือกไว้ในเวอร์ชันเก่ามีความหมายตามเวอร์ชันนี้แล้ว
- แก้บัค: สีของส่วนข้างๆ อาจเลอะเข้ามาที่ขอบชิ้นส่วนบน Atlas
- แก้บัค: PhysBone ที่อยู่ในสายของ PhysBone อื่นอาจแกว่งต่างไปหลังรวม
- แก้บัค: วัตถุที่ Tool อื่นหาจาก Path อาจหายไปเมื่อรวม PhysBone
- แก้บัค: จัดการ Texture แบบ HDR, Texture ที่ไม่มี Mipmap และ Mesh ที่ Bone หายได้ถูกต้อง
- แก้บัค: รายงานเคยแสดง Material Slot ของการรวมที่ถูกยกเลิกแล้ว

## 1.1.0 - 2026-12-29

**What's Changed**

- New: **Shrink textures: High Quality** (part of Medium). Every texture, and every single part of it, gets the smallest size that still looks the same from 30 cm away. The sizes are really made and compared with the original on the surface of the avatar. Inspired by the High Quality preset of Avatar Compressor (LAC) by Limitex.
- New: **Shrink textures: Compact** (part of High) goes a little further and replaces the old setting for soft and outline textures.
- Faint lines, as in hair, and the shine of matcaps are looked after separately, because they are the first thing to get lost in a smaller texture.
- Sizes no longer have to be halved: 3/4, 1/2, 3/8 and so on, also different for width and height.
- Smaller textures are corrected so that lines and patterns stay as sharp as possible, without colors from the unused background at the borders.
- Every texture type on an Atlas has its own size. Masks and outline colors can be smaller than the picture they belong to.
- Uses the format with the best quality for its size: BC5 for normal maps, BC7 for textures that were made smaller, BC4 for masks with one channel.
- New list **Textures to leave as they are**.
- The result shows every smaller texture with its size and memory before and after.
- Avatar Compressor on the same avatar no longer shrinks textures that this tool has already judged.
- Fixed: far away, some parts of an Atlas could show wrong colors, because small mip levels with an uneven size were compressed wrongly.
- Fixed: the strands of fur keep their direction when meshes are merged.
- Fixed: with more than one scene open, the clone could appear in another scene than the avatar.
- Saving the finished files is much faster, also during an upload.
- lilToon materials with glitter can share an Atlas now.

**มีอะไรเปลี่ยนแปลง**

- ใหม่: **ลดขนาด Texture: High Quality** (อยู่ใน Medium) ทุก Texture และทุกชิ้นส่วนได้ขนาดเล็กที่สุดที่ยังดูเหมือนเดิมจากระยะ 30 ซม. โดยลองสร้างจริงแล้วเทียบกับต้นฉบับบนผิวอวตาร ได้แรงบันดาลใจจาก Preset High Quality ของ Avatar Compressor (LAC) โดย Limitex
- ใหม่: **ลดขนาด Texture: Compact** (อยู่ใน High) ลดแรงขึ้นอีกเล็กน้อย แทนตัวเลือกเดิมของ Texture เนื้อนุ่มและเส้นขอบ
- ดูแลเส้นจางๆ เช่น เส้นผม และความเงาของ Matcap แยกต่างหาก เพราะเป็นสิ่งแรกที่หายเมื่อ Texture เล็กลง
- ไม่ต้องลดทีละครึ่งแล้ว ใช้ 3/4, 1/2, 3/8 และอื่นๆ ได้ และกว้างกับสูงต่างกันได้
- ปรับแก้ Texture ที่เล็กลงให้เส้นและลายคมที่สุด โดยไม่มีสีพื้นหลังที่ไม่ได้ใช้เลอะที่ขอบ
- Texture แต่ละชนิดบน Atlas มีขนาดของตัวเอง Mask และสีเส้นขอบเล็กกว่าภาพหลักได้
- ใช้ Format ที่คุณภาพดีที่สุดต่อขนาด: BC5 สำหรับ Normal Map, BC7 สำหรับ Texture ที่เล็กลง และ BC4 สำหรับ Mask ช่องสีเดียว
- รายการใหม่ **Texture ที่ให้คงเดิม**
- ผลลัพธ์แสดง Texture ที่เล็กลงทุกอัน พร้อมขนาดและหน่วยความจำก่อนและหลัง
- Avatar Compressor บนอวตารเดียวกันจะไม่ลด Texture ที่ Tool นี้ประเมินแล้วซ้ำ
- แก้บัค: มองจากไกล บางส่วนของ Atlas อาจสีเพี้ยน เพราะ Mip เล็กที่ขนาดไม่ลงตัวถูกบีบอัดผิด
- แก้บัค: ทิศทางของเส้นขนคงเดิมเมื่อรวม Mesh
- แก้บัค: เมื่อเปิดหลายฉาก โคลนอาจไปอยู่คนละฉากกับอวตาร
- บันทึกไฟล์เร็วขึ้นมาก รวมถึงตอนอัปโหลด
- Material ของ lilToon ที่มี Glitter ใช้ Atlas ร่วมกันได้แล้ว

## 1.0.0 - 2026-12-28

**What's Changed**

- New look: cards for every zone (Mesh, Material, Texture, Bone, PhysBone, Animator, Avatar) with icons, before/after tiles and material pictures.
- Presets Low, Medium (Recommend) and High.
- Two ways to use it: **Create Clone Avatar** or the component with **Apply on Upload**. Buttons for Preview, Revert and Debug.
- Languages: English, 日本語, ไทย, 한국어, 简体中文. Every setting has a full explanation on hover.
- Exclude list for objects that must stay as they are.
- Made for Modular Avatar: outfits are optimized before Modular Avatar joins them, the animator afterwards. Also works together with VRCFury, d4rkAvatarOptimizer, AAO: Avatar Optimizer, Avatar Compressor and PCSS4VRC.
- New on upload: simple FX layers become one Direct Blend Tree (on/off switches and layers that pick one of several things), useless FX layers are removed, PhysBones of hidden clothes stop.
- Atlases for lilToon, Poiyomi Toon, Poiyomi Pro and NonToon. Materials with different colors or effects can share an Atlas.
- The look of merged pieces is compared before and after. A merge that looks different is taken back.
- Clones are named `Name (Optimized)`. Their files are in `Poko Optimized Tool/Generated`.

**มีอะไรเปลี่ยนแปลง**

- หน้าตาใหม่: การ์ดแยกตามโซน (Mesh, Material, Texture, Bone, PhysBone, Animator, Avatar) มีไอคอน ช่องก่อนและหลัง และภาพ Material
- Preset แบบ Low, Medium (Recommend) และ High
- ใช้ได้สองแบบ: **Create Clone Avatar** หรือ Component ที่มี **Apply on Upload** พร้อมปุ่ม Preview, Revert และ Debug
- ภาษา: English, 日本語, ไทย, 한국어, 简体中文 ทุกตัวเลือกมีคำอธิบายเต็มเมื่อชี้เมาส์
- รายการยกเว้นสำหรับ Object ที่ต้องคงเดิม
- ทำมาเพื่อ Modular Avatar: Optimize ชุดก่อน Modular Avatar รวม และ Optimize Animator ทีหลัง ใช้ร่วมกับ VRCFury, d4rkAvatarOptimizer, AAO: Avatar Optimizer, Avatar Compressor และ PCSS4VRC ได้
- ใหม่ตอนอัปโหลด: FX Layer แบบง่ายรวมเป็น Direct Blend Tree เดียว (สวิตช์เปิดปิด และ Layer ที่เลือกหนึ่งจากหลายอย่าง) ลบ FX Layer ที่ไม่มีประโยชน์ และหยุด PhysBone ของชุดที่ซ่อนอยู่
- Atlas สำหรับ lilToon, Poiyomi Toon, Poiyomi Pro และ NonToon โดย Material ที่สีหรือเอฟเฟกต์ต่างกันใช้ร่วมกันได้
- เทียบหน้าตาของชิ้นที่รวมก่อนและหลัง ถ้าต่างไปจะยกเลิกการรวมนั้น
- โคลนใช้ชื่อ `ชื่อ (Optimized)` และเก็บไฟล์ไว้ที่ `Poko Optimized Tool/Generated`
