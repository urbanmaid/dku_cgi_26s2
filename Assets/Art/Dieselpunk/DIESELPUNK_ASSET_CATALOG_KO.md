# 디젤펑크 × 마법 세계관 AA급 에셋 라이브러리 가이드

> **컨셉 기준**: 아트 기획서 (디젤펑크 + 마법 세계 / 마녀배달부 키키 · 강연금 · 하울 · 1900년대 영국 초반 / Chibitic · Gothic · Dieselpunk)
> **적용 팔레트 6색**: `#25282A`(차콜 블랙), `#874B32`(러스트 브라운), `#454D52`(건메탈 그레이), `#B08D57`(앤티크 브라스), `#C0B49A`(더티 베이지), `#642E32`(딥 버건디)

---

## 1. 바로 끌어다 쓰는 유니티 프리팹 37종 (`Assets/Prefabs/Dieselpunk/`)
모든 블렌더 제작 `.fbx` 모델은 팀의 **`LinaStyle/StylizedSoftLit_URP` 셰이더 + 기획서 6색 팔레트 + Poly Haven 2K PBR 노멀/디퓨즈 맵**이 자동 연결된 프리팹으로 준비되어 있습니다.
*(유니티 상단 메뉴 `Tools > City Courier > Setup Dieselpunk Village Materials & Prefabs`로 언제든 재생성 가능)*

### ⭐ 원클릭 데모 마을 블록
- `PF_DP_DemoVillageStreetBlock.prefab` — 씬에 드래그 한 번으로 자갈길, 철교, 999 증기기관차, 올드 트램, 시계탑, 분수대 광장, 빅토리아 상점가, 가로등이 조합된 자연스러운 디젤펑크 마을을 바로 확인 및 셰이더 테스트 가능!

### 🚂 기차 & 올드 트램 장애물 (`Vehicles/`, `Railway/`) — *충돌체(MeshCollider) 자동 포함*
| 프리팹 이름 | 설명 |
|---|---|
| `PF_DP_SteamLocomotive_999` | 은하철도 999(JNR C62) × 1900년대 영국 스타일 증기기관차 (보일러, 황동 밴드, 굴뚝, 14스포크 동륜 3쌍, 커넥팅 로드, 카우캐처, 전조등) |
| `PF_DP_SteamTender` | 기관차 전용 8륜 석탄 탄수차 (석탄 더미, 후면 랜턴, 사다리) |
| `PF_DP_VintageCoach` | 1900년대 고딕 럭셔리 객차 (버건디/베이지/황동 트림, 클레어스토리 지붕, 아치 창문) |
| `PF_DP_OldTram_Chibitic` | 지브리틱/치비틱 비율의 올드 노선전차·트램 (둥근 차체, 아치 창문, 다이아몬드 팬터그래프, 황동 전조등 — 메인 파쿠르 장애물!) |
| `PF_DP_RailwayTrack_10m` | 자갈 노반 + 침목 + I빔 철제 레일 (10m 단위 모듈) |
| `PF_DP_Viaduct_Arch_16m` | `WELCOME TO ACROPOLIS` 컨셉 석조 아치 고가철교 (16m 모듈, 높이 8m, 상부 철로 + 가로등 + 난간) |
| `PF_DP_Station_Canopy_16m` | 1900년대 영국 런던 주철 아치 철도역 지붕 캐노피 + 플랫폼 + 매달린 둥근 가스등 |

### 🏘️ 자연스러운 1900년대 영국 고딕×디젤펑크 마을 건물 8종 (`Buildings/`)
- `PF_DP_House_Mansard_Shop_A` — 3층 만사드 지붕 상점가 (줄무늬 어닝, 도머 창문, 줄리엣 발코니, 석조 코너 퀸, 굴뚝)
- `PF_DP_House_GothicGable_B` — 고딕 박공 + 튜더 목조 프레임 + 돌출 팔각 베이 윈도우 타운하우스
- `PF_DP_House_CornerTurret_C` — 키키/하울 감성 모퉁이 원형 포탑(마녀 모자 첨탑) 상점/빵집
- `PF_DP_House_TallBrick_D` — 4층 런던 적벽돌 테라스 하우스 + 외벽 노출 증기 배관
- `PF_DP_House_WitchWorkshop_E` — 마녀 공돌이 공방 (외부 대형 황동 보일러 탱크, 맞물린 톱니바퀴, 다락 크레인 호이스트, 아케인 랜턴 창)
- `PF_DP_ClockTower_Gothic` — 28m 마을 중앙 랜드마크 고딕 시계탑 (4면 대형 발광 시계판, 로마 눈금/시침·분침, 노출 황동 기어, 첨탑)
- `PF_DP_BoilerFactory_Hall` — 디젤펑크 보일러 발전소 (19m 대형 벽돌 굴뚝 + 외부 쌍둥이 황동 압력 탱크)
- `PF_DP_TownArchGate` — `WELCOME TO ACROPOLIS` 스타일 마을 진입 대형 아치 게이트

### 🧱 토목/지형 연결 모듈 4종 (`Civil/`) — *충돌체(MeshCollider) 자동 포함*
- `PF_DP_CobbleRoad_8m` (8m 자갈길 + 인도/연석 + 배수구)
- `PF_DP_CobblePlaza_12m` (12m×12m 마을 광장 자갈 타일 + 중앙 황동 링)
- `PF_DP_RetainingWall_8m` (8m 석조 옹벽 + 부벽 + 상부 철제 난간 — 높낮이 지형 연결용)
- `PF_DP_StoneStaircase_Wide` (5m 폭 마을 대리석/석조 계단 + 황동 구체 기둥)

### 🏮 거리 소품, 분수대, 가로등 & 가로수 17종 (`Props/`)
- `PF_DP_PlazaFountain` (광장 중앙 2단 석조·황동 분수대)
- `PF_DP_VictorianLamp_Double` / `PF_DP_VictorianLamp_Single` / `PF_DP_WallLantern_Bracket` (빅토리아 주철 2구·1구·벽부착 가스등)
- `PF_DP_GothicFence_4m` / `PF_DP_IronGate_Pillar` / `PF_DP_Bollard_Chain_3m` (고딕 주철 울타리, 석조 문주, 쇠사슬 볼라드)
- `PF_DP_SteamPipe_OverheadArch` (도로 위를 가로지르는 대형 리벳 증기 배관 아치 + 밸브/압력계)
- `PF_DP_GearCluster_Wall` (벽타기/공방 외벽용 맞물린 3연동 황동 톱니바퀴)
- `PF_DP_ParkBench_Victorian` / `PF_DP_WoodenHandcart` / `PF_DP_MarketStall_Awning` / `PF_DP_PostBox_Victorian` / `PF_DP_ShopSign_Hanging`
- `PF_DP_MagicBroom_Rack` (마녀 배달부 빗자루 거치대)
- `PF_DP_StreetTree_Autumn` / `PF_DP_StreetTree_Pine` (지브리풍 가을 버건디·소나무 가로수 + 석조 화단)

---

## 2. 공개 CC0 스튜디오 스캔 에셋 팩 (`Assets/Art/Dieselpunk/CC0_PolyHaven/`)
**Poly Haven 100% CC0 (상업/비상업 완전 무료, 출처 표기 불필요)** 에서 엄선해 프로젝트에 직접 탑재했습니다:
- **실사/고정밀 3D 모델 `.fbx` 58종 (`Models/`)**:
  - **거리/조명**: `street_lamp_01`, `street_lamp_02`, `Lantern_01`, `industrial_wall_lamp`, `industrial_wall_sconce`, `lantern_chandelier_01`, `Chandelier_01`, `Chandelier_03`, `brass_candleholders`, `vintage_oil_lamp`
  - **디젤펑크/공방/공돌이 소품**: `modular_industrial_pipes_01`, `barrel_stove`, `tool_cart`, `industrial_storage_cart`, `metal_toolbox`, `metal_tool_chest`, `pipe_wrench`, `adjustable_wrench`, `seadogs_compass`, `vintage_microscope`, `old_gas_mask`, `utility_box_02`, `power_box_01`, `fire_hydrant`, `Barrel_01`
  - **고딕/빅토리아/마녀 상점 소품**: `large_castle_door`, `vintage_grandfather_clock_01`, `vintage_telephone_wall_clock`, `mantel_clock_01`, `alarm_clock_01`, `vintage_pocket_watch`, `GothicCabinet_01`, `GothicCommode_01`, `gothic_coffee_table`, `wooden_bookshelf_worn`, `book_encyclopedia_set_01`, `concrete_cat_statue`, `marble_bust_01`, `treasure_chest`, `vintage_suitcase`, `spinning_wheel_01`, `Camera_01`, `wine_bottles_01`, `brass_goblets`, `brass_pot_01`, `brass_pan_01`, `brass_vase_01`, `brass_vase_02`
  - **마을 거리/구조물**: `modular_fort_01`, `painted_wooden_bench`, `CoffeeCart_01`, `wooden_crate_01`, `wooden_crate_02`, `wine_barrel_01`, `wooden_bucket_02`, `wooden_table_02`, `steel_frame_shelves_01`, `rock_moss_set_02`
- **2K PBR 텍스처 19세트 (`Textures/`)**: 자갈길(`cobblestone_*`), 런던 적벽돌(`castle_brick_02_red`, `red_brick_03`), 슬레이트 지붕(`roof_slates_02/03`), 녹슨 철(`rusty_metal_02/04`), 고딕 석조(`medieval_blocks_03`, `rustic_stone_wall_02`), 다크 우드(`dark_wood`), 회벽(`painted_plaster_wall`)
- **2K 밤거리 HDRI 스카이박스 2종 (`HDRIs/`)**: `cobblestone_street_night_2k.hdr`, `canary_wharf_2k.hdr`

---

## 3. 마스터링된 48kHz 16-bit WAV 오디오 23종 (`Assets/Audio/Dieselpunk/`)
실제 심포니 오케스트라 녹음 + 실제 증기기관차/런던 빅벤/유럽 트램/빗소리/콘서트 하프 원음을 48kHz 16-bit PCM `.wav`로 마스터링했습니다. (상세 라이선스: `Assets/Audio/Dieselpunk/AUDIO_CREDITS_AND_GUIDE.md`)
- **오케스트라 BGM 루프 4곡**: `BGM_DP_Parkour_MountainKing_Loop.wav`, `BGM_DP_TownLobby_MagicWaltz_Loop.wav`, `BGM_DP_GothicDistrict_DanseMacabre_Loop.wav`, `BGM_DP_ViaductChase_HungarianDance_Loop.wav`
- **현장 녹음 환경음 루프 2종**: `AMB_DP_RainyLondonNight_Loop.wav`, `AMB_DP_OldTramRunning_Loop.wav`
- **증기기관차·트램·종소리·파쿠르 액션 SFX 17종**: 증기 기적, 기관차 통과음, 트램 황동 벨, 빅벤 종소리, 천둥, 마법 하프, 자갈길 발소리 3종, 마법 점프, 착지 충격, 철판+증기 슬라이드, 벽타기, 공중 급강하, 피격, 체크포인트, 골인 팡파르

---

## 4. 추가 참고: 캐릭터(마녀+공돌이+액션포즈) 및 추가 오픈소스 링크
- **마녀 여캐 + 공돌이 + 파쿠르 액션 애니메이션 (가장 빠른 AA급 제작 루트)**:
  1. [VRoid Studio (무료)](https://vroid.com/en/studio)로 지브리/애니메 비율 마녀 여캐 + 고글/가죽 공방 의상 제작 (`.vrm` → Blender/UniVRM으로 `.fbx` 변환)
  2. [Adobe Mixamo (무료)](https://www.mixamo.com/) 업로드 → 자동 리깅 + 파쿠르 달리기/점프/슬라이드/벽타기/착지/아이들 애니메이션 `.fbx` 수십 종 무료 추출!
- **추가 오픈소스 무료 3D 모델 링크 (로그인 후 직접 다운로드 가능)**:
  - Quaternius CC0 Modular Train Pack: https://quaternius.com/packs/modulartrain.html
  - Quaternius CC0 Medieval Village Pack: https://quaternius.com/packs/medievalvillage.html
  - Sketchfab 무료 Gravity-Tram (Stylized): https://sketchfab.com/3d-models/gravity-tram-stylized-7522d05777174e97a3eb64ff1929381c
  - Sketchfab 무료 Vintage Old Tram: https://sketchfab.com/3d-models/vintage-old-tram-d27905b63bc0412e8b61e2fba49d799b
  - Sketchfab 무료 Victorian Elevated Railway Station: https://sketchfab.com/3d-models/victorian-elevated-railway-station-78c0e7132ed64fbd9047e86dfc83e3fb
  - Sketchfab 무료 Fantasy Locomotive Train: https://sketchfab.com/3d-models/fantasy-locomotive-train-free-3d-model-34kviews4comment
