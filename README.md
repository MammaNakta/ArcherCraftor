# ArcherCraftor (아처크래프터) - 기초 프로토타입 뼈대

> 《이스케이프 프롬 덕코프(Escape from Duckov)》 스타일의 **3D 로우폴리 탑다운 쿼터뷰** + **궁술 탄막 상쇄(카운터샷) 액션** 프로토타입 프로젝트입니다.

---

## 🎮 핵심 조작법 (Controls)

| 키 입력 | 동작 | 설명 |
| :--- | :--- | :--- |
| **W, A, S, D** | 이동 | 캐릭터 이동 (탑다운 쿼터뷰 평면 기준) |
| **마우스 이동** | 조준 & 회전 | 마우스 커서 방향으로 궁수 캐릭터 360도 실시간 회전 |
| **마우스 휠 (Scroll)** | **특수 화살 선택** | 휠을 굴려 특수 화살 탄종(충격, 화염, 서리, 번개 등) 즉시 순환 선택 |
| **좌클릭 (탭/홀드)** | **기본 화살 발사 (속사/차징)** | [무한 탄약] 빠른 탄막 요격/상쇄(탭) 및 관통 파워샷(홀드) |
| **우클릭 (탭/홀드)** | **특수 화살 발사 (속사/차징)** | [제작 소모] 선택된 특수 화살 즉발 발사(탭) 및 광역/특수 기믹 강화(홀드) |
| **Space Bar** | 대시 (회피) | 이동 방향으로 순간 대시 (무적 회피) |
| **R 키** | 씬 재시작 | 테스트 샌드박스 즉시 리셋 |

---

## 🚀 빠른 시작 가이드 (Unity Editor)

1. **Unity Hub**를 실행합니다.
2. **[열기(Open)]** 버튼을 누르고 **클론한 프로젝트 폴더**를 선택합니다.
   - 권장 에디터 버전: **Unity 6 (6000.3.22f1)** 또는 2022.3 LTS 이상
3. 프로젝트가 로드된 후 상단 메뉴바를 확인합니다:
   - **`[ArcherCraftor] -> [Setup Prototype Sandbox Scene]`** 클릭!
4. 클릭 한 번으로 바닥, 장애물 기둥, 궁수 플레이어, 적 골렘, 탄막/화살 프리팹, 쿼터뷰 카메라, FOV 시야각 메시, 조준선 UI가 자동으로 완벽하게 구성되어 **`Assets/Scenes/PrototypeSandbox.unity`**로 저장됩니다.
5. 에디터 상단의 **[ ▶ Play ]** 버튼을 누르면 즉시 플레이 가능합니다!

---

## 📦 하이브리드 에셋 관리 및 구글 드라이브 동기화 가이드 (`Git LFS` + `sync-assets.ps1`)

GitHub 무료 플랜의 **Git LFS 월 10 GiB 한도**를 안전하게 활용하기 위해, 에셋을 **일반 Git(텍스트) / Git LFS(인게임 2D 바이너리) / Google Drive(대용량 원본·번들)** 3계층으로 분리 관리합니다.

| 구분 | 관리 방식 | 포함 대상 |
| :--- | :--- | :--- |
| **일반 Git (텍스트)** | `git commit` & `push` | 스크립트(`.cs`), 씬(`.unity`), 프리팹(`.prefab`), 머티리얼(`.mat`), `.asset`, `.anim`, `.controller`, `.meta` |
| **Git LFS (인게임 2D)** | `git lfs` 자동 동기화 | 스프라이트/이미지(`.png`, `.jpg`, `.tga`, `.webp` 등), 사운드(`.wav`, `.ogg`, `.mp3` 등), 폰트(`.ttf`, `.otf` 등) |
| **구글 드라이브 (대용량)** | `scripts/sync-assets.ps1` | 작업 원본(`.psd`, `.aseprite`, `.clip` 등), 3D(`.fbx`, `.blend`), 영상(`.mp4`), `.unitypackage`, `Assets/ExternalAssets/` + 각 `.meta` |

```powershell
# 최초 1회: 팀원 PC에서 Git LFS 훅 활성화
git lfs install

# 0) (선택) 대용량 원본용 구글 드라이브 zip 경로 1회 등록 (.asset-sync.local.json에 저장)
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -SetDefaultArchive "구글드라이브경로\ArcherCraftor_Assets.zip"

# 1) 현재 Git LFS / Google Drive 에셋 현황 확인
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Status

# 2) 대용량 원본 내보내기(추출): Unity에서 .meta 생성 후 Drive용 zip 생성 (.meta 누락 시 자동 차단)
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Export

# 3) 대용량 원본 복원(가져오기): git pull 후 Drive용 zip을 풀어 원래 Assets/ 경로에 복원
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Import -CleanBeforeImport
```

> **중요**: 인게임 2D 스프라이트/사운드/폰트는 평소대로 `git pull`/`push`만으로 동기화됩니다. 구글 드라이브 대상 대용량 원본이나 `ExternalAssets/`를 추가한 뒤 `-Export` 하기 전에는 **반드시 Unity 에디터를 열어 `.meta` 파일이 생성되게 해 주세요.**

---

## 📂 프로젝트 아키텍처 구조

```
Assets/
├── Scripts/
│   ├── Combat/
│   │   ├── ArrowProjectile.cs     # 관통 및 자석 히트박스(OverlapSphere) 기반 탄막 상쇄
│   │   ├── EnemyBullet.cs         # 적 탄막 투사체 및 패링(OnParried) 연동
│   │   ├── Health.cs / IDamageable.cs # 피격/체력 및 무적/사망 처리
│   │   └── ImpactEffect.cs        # 충돌 스파크/이펙트 자동 파괴
│   ├── Player/
│   │   ├── PlayerController.cs    # 쿼터뷰 이동, 마우스 회전, 대시
│   │   └── PlayerBow.cs           # 퀵샷 vs 차징 파워샷 발사 및 화살 변경 시스템
│   ├── Enemy/
│   │   ├── EnemyAI.cs             # 카이팅 거리 유지 및 탄막 공격 인공지능
│   │   └── EnemyBulletEmitter.cs  # 단발 조준, 부채꼴 확산, 360도 링 탄막 생성기
│   ├── Vision/
│   │   └── FieldOfView.cs         # 덕코프식 장애물 차단 절차적 원뿔 시야각 메시
│   ├── Core/
│   │   ├── TopDownCameraFollow.cs # 60도 쿼터뷰 + 마우스 조준 방향 Aim Peek 시야 확장
│   │   └── GameManager.cs         # 상쇄 횟수 통계 및 게임 루프 관리
│   ├── UI/
│   │   ├── AimReticleUI.cs        # 마우스 크로스헤어, 사거리 링, 차징 게이지 UI
│   │   └── InGameHUD.cs           # HP 슬라이더 및 플레이어 상태
│   └── Editor/
│       └── ArcherCraftorSceneBuilder.cs # 1클릭 자동 프로토타입 씬 빌더 도구
├── Prefabs/                       # 자동 생성된 화살, 탄환, 스파크 프리팹
├── Materials/                     # URP 셰이더 기반 컬러 머티리얼
└── Scenes/                        # 샌드박스 씬
```

---

## 📚 기획 및 설정 문서 (Docs)
- [에이전트 개발 하네스 규약 (AGENTS.md)](AGENTS.md) : 프로젝트 규칙, 어셈블리 경계, 텍스트(Git) vs 바이너리(구글 드라이브) 분리 원칙
- [시스템 아키텍처 문서 (ARCHITECTURE.md)](docs/ARCHITECTURE.md) : 어셈블리 계층, 이벤트 시퀀스, 테스트 전략
- [태스크 로드맵 및 백로그 (TASKS.md)](docs/TASKS.md) : 하네스 구축 현황 및 구현 백로그
- [게임 기획 및 컨셉 문서 (GameConcept.md)](docs/GameConcept.md) : 조작 체계, 탄막 상쇄, 현장 즉석 제작 시스템
- [스토리 및 세계관 문서 (Story.md)](docs/Story.md) : 세계관 배경, 주인공 설정, 챕터별 서사 및 연출 방식
