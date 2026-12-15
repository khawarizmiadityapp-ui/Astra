# Project ASTRA

**Project ASTRA** adalah game **single-player, offline-first, anime-style 2D JRPG** untuk **Android (Landscape)** yang dikembangkan sebagai proyek indie solo menggunakan **Unity 6 (URP 2D)**.

Pemain dapat memilih satu dari dua protagonis utama—**Auren (Female MC)** atau **Mika (Male MC)**—dan menjelajahi dunia fantasi **Luminara Village** dalam perspektif *top-down 2D three-quarter* bergaya HD pixel art, lengkap dengan dialog bergaya anime dan rencana pertarungan *turn-based party combat*.

---

## Informasi Proyek

| Aspek | Detail |
| :--- | :--- |
| **Judul Proyek** | Project ASTRA |
| **Engine** | Unity 6 (`6000.7.0f1` / kompatibel Unity 6.3+ LTS) |
| **Render Pipeline** | Universal Render Pipeline (URP) — Universal 2D |
| **Bahasa Pemrograman** | C# |
| **Platform Target** | Android (ARM64, IL2CPP) |
| **Orientasi Layar** | Landscape (Landscape Left & Landscape Right) |
| **Genre** | Anime 2D Story-Driven JRPG |
| **Mode** | Single-Player, Offline-First |
| **Protagonis** | Dual Protagonist — **Auren** (Female) & **Mika** (Male) |

---

## Fitur yang Sudah Diimplementasikan

### 1. Fondasi Pergerakan & Input (`Player`, `Input`, `UI`)
- **Kontroler Top-Down 2D (`PlayerMovement2D`)**: berbasis `Rigidbody2D` (`linearVelocity`, zero gravity, rotasi terkunci, interpolasi halus) dengan dukungan 4 arah dan diagonal ternormalisasi.
- **Pemisahan Input (`PlayerInputReader`)**: menggunakan Unity Input System (`WASD` / `Arrow Keys`) untuk pengujian di Editor sekaligus terintegrasi dengan `VirtualJoystick` untuk kontrol sentuh Android.
- **Virtual Joystick (`VirtualJoystick`)**: dibangun dengan antarmuka pointer Unity UI (`IPointerDownHandler`, `IDragHandler`, `IPointerUpHandler`), dead zone, dan jangkauan tuas yang dapat diatur di sudut kiri bawah layar.

### 2. Sistem Kamera 2D (`Camera`)
- **`CameraFollow2D`**: mengikuti pemain dengan halus (`Vector3.SmoothDamp`), rotasi terkunci `0`, kompatibel kamera ortografik 2D, dan mendukung **Camera Bounds** agar area kosong di luar peta tidak pernah terlihat.

### 3. Animasi 8 Arah & Dual Protagonist (`Animation`, `Core`, `Player`)
- **Animasi 8 State**: `Idle` dan `Walk` untuk 4 arah (`Down`, `Up`, `Left`, `Right`) menggunakan *2D Simple Directional Blend Trees* dengan parameter `MoveX`, `MoveY`, dan `IsMoving` (`PlayerAnimatorParameters`).
- **Arsitektur Dual Protagonist**: `PlayerCharacter` enum, `ProtagonistData` ScriptableObject, `ProtagonistPresenter`, dan `GameSession` sehingga **Auren** dan **Mika** berbagi sistem gameplay yang sama sambil memiliki sprite, portrait, animasi, dan nama/dialog masing-masing.

### 4. Map Modular Luminara Village (`Art/Environments`, `Tilemaps`)
- Peta modular **56 × 40 tile** berbasis **Unity Tilemap** (rumput, bunga liar, alun-alun cobblestone, jalan tanah, sungai biru dengan collider, dan jembatan batu).
- **Y-Sorting 2D (`Custom Axis: 0, 1, 0`)** pada `Renderer2D.asset` sehingga karakter dapat berjalan secara realistis di depan maupun di belakang bangunan, air mancur kristal, pohon, dan properti desa.

### 5. Alur Awal, Dialog Anime & NPC (`UI`, `Dialogue`, `Stories`)
- **Alur Scene**: `MainMenu` (Title Screen + Pemilihan Protagonis Auren/Mika) → `PrototypeWorld` (Luminara Village) → **Dialog Pembuka** otomatis → Eksplorasi & interaksi dengan **NPC Pemandu Desa**.
- **Sistem Dialog (`DialogueData`, `DialogueManager`)**: kotak dialog anime dengan portrait karakter, nama pembicara dinamis (`{MC}`), efek ketik (*typewriter*), dukungan tap layar / `Space` / `Enter` / `E`, serta penguncian gerak otomatis selama dialog berlangsung.
- **Interaksi NPC (`NpcInteractable`)**: deteksi jarak dekat dengan indikator visual di atas NPC + tombol sentuh `BICARA [E]` di kanan bawah layar.

### 6. Tool Auto-Setup Editor (`Scripts/Editor`)
- **`AstraFoundationSetup`**: menu satu klik (`Tools → Astra → Auto-Setup Everything (PrototypeWorld)`) untuk memotong sprite sheet, menghasilkan 16 klip animasi + 2 Animator Controller, membuat aset data/tile/dialog, merakit scene `MainMenu` dan `PrototypeWorld`, serta mengatur Android Player Settings secara otomatis.

---

## Struktur Folder (`Assets/_Project/`)

```text
Assets/_Project/
├── Animations/          # Klip animasi & Animator Controller (FemaleMC, MaleMC)
├── Art/
│   ├── Characters/      # Sprite sheet jalan 4x4 (FemaleMC & MaleMC)
│   ├── Effects/         # Efek visual (pengembangan lanjutan)
│   ├── Environments/    # Ground tileset 4x4, props 3x3, buildings 2x2
│   └── Portraits/       # Portrait karakter & referensi konsep
├── Audio/
│   ├── Music/           # BGM (pengembangan lanjutan)
│   └── SFX/             # Efek suara (pengembangan lanjutan)
├── Data/
│   ├── Characters/      # Protagonist_Female.asset & Protagonist_Male.asset
│   ├── Items/           # Data item (pengembangan lanjutan)
│   ├── Quests/          # Data quest (pengembangan lanjutan)
│   └── Skills/          # Data skill (pengembangan lanjutan)
├── Prefabs/
│   ├── Characters/      # Player.prefab
│   ├── Environment/     # Prefab environment
│   └── UI/              # VirtualJoystick.prefab
├── Scenes/
│   ├── Bootstrap/       # Boot.unity
│   ├── Combat/          # Scene combat (pengembangan lanjutan)
│   ├── MainMenu/        # MainMenu.unity
│   └── World/           # PrototypeWorld.unity (Luminara Village)
├── Scripts/
│   ├── Animation/       # PlayerAnimatorParameters.cs
│   ├── Camera/          # CameraFollow2D.cs
│   ├── Combat/          # (pengembangan lanjutan)
│   ├── Core/            # PlayerCharacter.cs, ProtagonistData.cs, GameSession.cs
│   ├── Dialogue/        # DialogueData.cs, DialogueManager.cs, NpcInteractable.cs
│   ├── Editor/          # AstraFoundationSetup.cs
│   ├── Input/           # PlayerInputReader.cs
│   ├── Inventory/       # (pengembangan lanjutan)
│   ├── Party/           # (pengembangan lanjutan)
│   ├── Player/          # PlayerMovement2D.cs, ProtagonistPresenter.cs
│   ├── Quest/           # (pengembangan lanjutan)
│   ├── SaveSystem/      # (pengembangan lanjutan)
│   └── UI/              # VirtualJoystick.cs, MainMenuController.cs
├── Settings/            # Konfigurasi proyek & build profile
├── Stories/             # Aset dialog (Dialogue_Intro_Luminara, Dialogue_NPC_Guide)
└── Tilemaps/            # Aset Tile & Tile Palette Luminara Village
```

---

## Cara Menjalankan di Unity Editor

1. Buka proyek di **Unity 6** (template Universal 2D).
2. Jika ingin merakit ulang seluruh aset & scene secara otomatis, pastikan Play Mode mati lalu klik:
   **`Tools → Astra → Auto-Setup Everything (PrototypeWorld)`**.
3. Buka `Assets/_Project/Scenes/MainMenu/MainMenu.unity` lalu tekan **Play (▶)**.
4. **Kontrol pengujian:**
   - **Menu & Dialog:** Klik / tap tombol atau tekan `Space` / `Enter` / `E`.
   - **Gerak (Editor):** `WASD` atau `Arrow Keys`, atau drag **Virtual Joystick** di kiri bawah.
   - **Interaksi NPC:** Dekati Pemandu Desa di dekat Air Mancur Kristal, lalu tekan `E` atau klik tombol **`BICARA [E]`**.

---

## Konfigurasi Build Android

1. Buka **File → Build Profiles** → pilih **Android** → **Switch Platform**.
2. Pastikan urutan scene aktif:
   1. `Assets/_Project/Scenes/MainMenu/MainMenu.unity`
   2. `Assets/_Project/Scenes/World/PrototypeWorld.unity`
   3. `Assets/_Project/Scenes/Bootstrap/Boot.unity`
3. Verifikasi di **Project Settings → Player → Android**:
   - **Package Name:** `com.astrastudio.projectastra` *(ganti sesuai domain rilis)*
   - **Orientation:** Auto Rotation (**Landscape Left** & **Landscape Right** saja)
   - **Scripting Backend:** `IL2CPP` dengan arsitektur **`ARM64`**
   - **Active Input Handling:** `Input System Package (New)`
4. Aktifkan **Development Build** untuk tahap prototyping, hubungkan perangkat Android (USB Debugging aktif), lalu klik **Build And Run**.

---

## Roadmap Pengembangan Berikutnya

- [ ] **Interior & Pintu Transisi** (masuk ke Inn, Guild Hall, Bakery Shop)
- [ ] **Sistem Quest & Jurnal Cerita**
- [ ] **Sistem Party & Turn-Based Combat** (termasuk latar *Battle Background* dan anggota party seperti Raven)
- [ ] **Sistem Inventory, Equipment & Shop**
- [ ] **Sistem Save/Load Offline (JSON / Local Storage)**
- [ ] **Audio BGM & SFX Luminara Village**
"# Astra" 
