# AGENTS.md — Kurir Kepulauan Melayang (Unity)

## 1. Project Overview
- **Judul Proyek:** Kurir Kepulauan Melayang (Working Title)
- **Engine & Pipeline:** Unity (3D URP — Universal Render Pipeline)
- **Genre & Vibe:** Cozy Adventure, Delivery Simulation, 3D Low-Poly Kartunis (Flat-Shaded / Color Palette Atlas)
- **Mode Permainan:** Single-player & Online Co-op Multiplayer (1–4 Pemain, Topologi Host-Client)
- **Paket Inti:** Unity Input System (prioritas Keyboard + Mouse) & Netcode for GameObjects (NGO)
- **Fase Saat Ini:** Fase 1 — Prototipe Inti (MVP / Greyboxing)

---

## 2. Pembagian Tugas Agen (Strict Separation of Concerns)

Untuk menghindari konflik kode dan tabrakan modifikasi file di Unity, setiap agen wajib mematuhi batas tanggung jawab berikut:

### A. OpenCode — System Architecture, Physics, & Netcode
Fokus pada logika inti, simulasi fisika, sinkronisasi jaringan, dan arsitektur data:
- Fisika pergerakan kapal udara (`AirshipController`, kemudi, momentum, arus angin).
- Sistem *moving platform* dan sinkronisasi karakter di atas kapal bergerak (`DeckPlatformHandler`, `PlayerMovement`).
- Arsitektur *multiplayer* Host-Client, *drop-in/drop-out* player spawning, dan RPC/NetworkVariable (`SessionManager`, `NetworkPlayerSpawner`).
- Sistem interaksi fisik kargo, *snap points*, dan alur misi (`CargoItem`, `CargoSnapSlot`, `DeliveryZone`, `DeliveryGameManager`).
- Struktur *ScriptableObject* untuk data paket dan konfigurasi kapal.

### B. Antigravity — 3D Assets, UI/UX, Shaders, & Visual Polish
Fokus penuh pada seluruh aset 3D, visualisasi dunia, antarmuka, dan kenyamanan tampilan pemain:
- Pengelolaan & integrasi seluruh model 3D (*Airship*, karakter kurir *chibi*, bioma pulau, properti lingkungan, dan model kargo).
- Material *flat-shaded* URP, pengaturan pencahayaan hangat/pastel, shader lautan awan, dan efek partikel (*VFX*).
- Menu koneksi *Host / Join Room*, HUD layar minimal, serta *Diegetic UI* di atas kapal (kompas fisik, peta meja, teropong).
- Pengaturan kamera pemain & kemudi (transisi kamera mulus, *camera follow/orbit*, *damping*).
- Pengaturan Audio Mixer, BGM, dan *SFX triggers*.

---

## 3. Struktur Folder & Kepemilikan Wilayah (`Assets/`)

```text
Assets/
├── Art/                  # [Antigravity] Model 3D, Material, Shader, & Color Palette Atlas
│   ├── Materials/
│   ├── Models/
│   │   ├── Airship/
│   │   ├── Characters/
│   │   ├── Environment/
│   │   └── Cargo/
│   └── Textures/
├── Audio/                # [Antigravity] BGM & SFX
├── Editor/               # [Antigravity] Editor tools & scene builders (tidak ikut di-build)
├── Prefabs/
│   ├── Airship/          # [Shared - Koordinasi] Prefab kapal utama & snap points
│   ├── Cargo/            # [OpenCode] Prefab objek fisik kargo
│   ├── Network/          # [OpenCode] NetworkManager & Player Prefab
│   └── UI/               # [Antigravity] Canvas, HUD, & komponen Diegetic UI
├── Scenes/               # [HATI-HATI] Jangan edit bersamaan (YAML merge conflict)
├── ScriptableObjects/    # [OpenCode] Data konfigurasi paket & statistik kapal
└── Scripts/
    ├── Core/             # [OpenCode] Game state & session manager
    ├── Network/          # [OpenCode] Netcode, spawning, & sinkronisasi
    ├── Airship/          # [OpenCode] Fisika kapal, helm, & deck platform handler
    ├── Player/           # [OpenCode] Movement, interaction, & animator bridge
    ├── Cargo/            # [OpenCode] Logika kargo & zona pengiriman
    ├── Camera/           # [Antigravity] Logika kamera & transisi sudut pandang
    └── UI/               # [Antigravity] Script HUD, menu, & diegetic UI
```

---

## 4. Checklist Pengembangan (Fase 1 — MVP)
- [x] Fisika dasar kapal udara & sistem moving platform (`AirshipController`, `DeckPlatformHandler`)
- [x] Pergerakan pemain & kamera third-person (`PlayerMovement`, `ThirdPersonCamera`)
- [x] Sistem interaksi untuk bergantian antara jalan kaki dan mengemudikan kapal (`AirshipHelm`, `PlayerInteraction`)