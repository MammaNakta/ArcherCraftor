# ArcherCraftor (아처크래프터) - 에이전트 개발 하네스 (AGENTS.md)

이 문서는 ArcherCraftor 프로젝트에서 작업하는 모든 AI 코딩 에이전트(Antigravity, Cursor, Claude Code 등)와 개발자를 위한 **표준 하네스(Harness) 규약 및 행동 지침서**입니다. 코드를 작성하거나 수정하기 전에 반드시 본 지침을 준수해야 합니다.

---

## 1. 프로젝트 정체성 및 기술 스택

- **프로젝트명**: ArcherCraftor (아처크래프터)
- **Git 저장소**: `https://github.com/MammaNakta/ArcherCraftor.git`
- **엔진 및 버전**: Unity 6 (6000.3.22f1) / Universal Render Pipeline (URP)
- **타겟 플랫폼**: PC (Steam / Standalone Windows), 키보드 & 마우스 조작
- **장르**: 고정 아이소메트릭 시점(2.5D/쿼터뷰) 궁술 액션 슈터 (Tactical Archery)
- **핵심 레퍼런스**: 《Escape from Duckov》 스타일의 시야각(FOV) + 차징 조준 궁술 액션 + 현장 즉석 제작(Field Crafting)
- **C# 버전**: C# 9.0 (.NET Standard 2.1)

---

## 2. 핵심 게임플레이 아키텍처 규칙

### 2.1. 듀얼 퀴버(Dual Quiver) & 조작 체계
1. **좌클릭 (Left Click) = 기본 화살 (무한 탄약)**
   - `탭 (Tap, 속사)`: 조준 각도 120°, 사거리 짧음. 근접 적 견제 및 빠른 대응.
   - `홀드 (Hold, 차징)`: 조준 각도 0°(완전 직선), 사거리 최대, 물리 피해 및 관통력 극대화.
2. **우클릭 (Right Click) = 특수 화살 (소모 탄약, 현장 즉석 조합)**
   - 휠 스크롤로 탄종 변경 (`충격(넉백)` ↔ `화염(폭발)` ↔ `서리(빙결)` ↔ `번개(연쇄 전격)` ↔ `독성(지속 방깎)`).
   - `탭`: 근접 위기 탈출 즉발 발사.
   - `홀드`: 광역 기믹 및 환경 상호작용 극대화.
3. **근접 무기 배제 원칙**:
   - 플레이어는 칼이나 주먹을 쓰지 않습니다.
   - 근접해오는 적은 **충격 화살(우클릭)** 또는 **속사(좌클릭 탭) + 대시(Space)**를 통해 카이팅 및 제어합니다.

### 2.2. 카메라 시점 및 가림 컷아웃 원칙 (Fixed Isometric & Occlusion Fade)
1. **고정 아이소메트릭 시점 + Aim Peek 유지 (마우스 회전 금지)**:
   - 카메라는 고정 아이소메트릭 `Orthographic` 시점을 유지하며, 마우스 자유 회전(Orbit/Drag Rotation) 기능을 넣지 않습니다.
   - 대신 기존 **Aim Peek**(마우스 조준 방향으로 카메라 평면 오프셋 확장)을 유지하여 시야 확보와 에임 안정성을 동시에 지킵니다.
2. **가슴 높이 Aim Plane & 발밑 그림자**:
   - 마우스 조준 레이캐스트 평면과 화살 비행 높이를 바닥(`Y = 0`)이 아닌 **가슴 높이(`aimPlaneHeight`, 권장 `0.8m`)**로 통일하고, 캐릭터/적 2D 빌보드는 **발바닥 중앙 피벗 + 발밑 그림자**로 실제 월드 위치를 명확히 표시합니다.
3. **가림 오브젝트 반투명 컷아웃 (Occlusion Fade)**:
   - 건물·나무 등 장애물 뒤에 플레이어가 가려질 때는 카메라 회전 대신 가리는 오브젝트만 반투명/디더 컷아웃 처리합니다.
   - 런타임 시선 판정은 `Physics.RaycastNonAlloc` / `SphereCastNonAlloc`을 사용하고, 머티리얼 제어는 반드시 `MaterialPropertyBlock`으로 처리합니다.

---

## 3. 어셈블리 및 코드 디렉토리 구조 (Assembly Boundaries)

모든 코드는 정의된 어셈블리 경계를 엄격히 준수해야 합니다.

```
Assets/
├── Scripts/
│   ├── ArcherCraftor.Runtime.asmdef      # 런타임 게임 시스템 루트 어셈블리
│   ├── Combat/                           # 투사체, 대미지, 체력
│   ├── Player/                           # 플레이어 컨트롤러, 활 발사/차징 로직
│   ├── Enemy/                            # 적 AI 상태머신, 탄막 에미터
│   ├── Crafting/                         # 재료 수집, 화살 즉석 조합, 퀴버 인벤토리
│   ├── Vision/                           # 절차적 시야각(FieldOfView) 원뿔 메시
│   ├── Core/                             # 카메라 팔로우, 게임 매니저, 이벤트 버스
│   ├── UI/                               # 조준선(AimReticle), HUD, 차징 게이지
│   └── Editor/
│       ├── ArcherCraftor.Editor.asmdef   # 에디터 전용 어셈블리 (Editor 플랫폼 한정)
│       └── ArcherCraftorSceneBuilder.cs  # 샌드박스 씬 원클릭 생성 도구
└── Tests/
    ├── EditMode/
    │   ├── ArcherCraftor.Tests.EditMode.asmdef # 에디트모드 단위 테스트 어셈블리
    │   ├── HealthTests.cs
    │   ├── AimChargeMathTests.cs
    │   └── FieldCraftingMathTests.cs
    ├── PlayMode/
    │   ├── ArcherCraftor.Tests.PlayMode.asmdef # 플레이모드 통합 테스트 어셈블리
    │   └── ArrowFlightPlayModeTests.cs
    └── Harness/
        └── TestHarnessHelper.cs          # 테스트 픽스처 및 목 객체 생성 헬퍼
```

---

## 4. 에이전트 행동 가드레일 (Golden Rules)

> [!IMPORTANT]
> 아래의 원칙을 위반하는 코드는 프로덕션에 병합될 수 없습니다.

1. **Unity `.meta` 파일 무결성 유지**:
   - C# 스크립트, 폴더, 머티리얼, 프리팹 생성/삭제 시 항상 일치하는 `.meta` 파일을 함께 생성하거나 삭제해야 합니다.
   - 고아 `.meta` 파일이나 메타 파일 누락은 Unity 컴파일 에러를 유발합니다.
2. **MonoBehaviour 순수성 및 도메인 로직 분리**:
   - 계산 수식(차징 각도, 사거리, 제작 비용, 스펙 계산)은 가급적 순수 C# 함수/클래스로 작성하여 EditMode 테스트에서 엔진 의존성 없이 즉시 검증 가능하게 만듭니다.
3. **가비지 컬렉션(GC) 알로케이션 최소화**:
   - `Update()`, `FixedUpdate()`, `LateUpdate()` 루프 내에서 `new`, `LINQ`, `FindObjectsOfType`, 문자열 접합(`+`), 동적 머티리얼 인스턴스(`.material`) 반복 접근을 사용하지 마십시오.
   - 물리 쿼리는 `Physics.OverlapSphereNonAlloc`, `Physics.RaycastNonAlloc` 등 `NonAlloc` 형태를 사용합니다.
4. **이벤트 기반 디커플링 (Event-Driven Decoupling)**:
   - UI와 Combat, Player 사이는 직접 참조 대신 `System.Action` 이벤트를 통해 결합도를 낮춥니다. (예: `OnHealthChanged`, `OnChargeUpdated`)
5. **하이브리드 에셋 관리 원칙 (Git + Git LFS + Google Drive)**:
   - GitHub 무료 플랜의 **Git LFS 월 10 GiB 한도**를 효율적으로 활용하기 위해 에셋을 용도·용량별 3계층으로 분리 관리합니다.
   - **일반 Git 관리 대상**: 코드(`.cs`), 씬(`.unity`), 프리팹(`.prefab`), 머티리얼(`.mat`), `.asset`, `.anim`, `.controller`, `.meta` 등 텍스트 파일.
   - **Git LFS 관리 대상 (`.gitattributes`, `filter=lfs`)**: 인게임 실사용 2D 바이너리 — 이미지/스프라이트(`.png`, `.jpg`, `.jpeg`, `.tga`, `.webp`, `.gif`, `.svg`), 오디오(`.wav`, `.ogg`, `.mp3`, `.flac`, `.m4a`, `.aif`, `.aiff`), 폰트(`.ttf`, `.otf`, `.fon`, `.fnt`). 팀원은 `git lfs install` 후 일반 `git pull`/`push`만으로 자동 동기화합니다.
   - **구글 드라이브 동기화 대상 (`.gitignore` 제외 + `scripts/sync-assets.ps1`)**: 대용량 작업 원본(`.psd`, `.psb`, `.aseprite`, `.ase`, `.clip`, `.ai`, `.tif`, `.tiff`, `.bmp`, `.exr`, `.hdr`), 3D 모델(`.fbx`, `.obj`, `.blend`, `.dae`, `.3ds`, `.max`, `.glb`, `.gltf`), 영상(`.mp4`, `.mov`, `.webm`, `.avi`, `.mkv`), 패키지/아카이브(`.unitypackage`, `.zip`, `.7z` 등) 및 `Assets/ExternalAssets/` 번들 폴더와 짝꿍 `.meta` 파일.
   - 구글 드라이브 대상 대용량 에셋을 추가/수정한 뒤에는 **반드시 Unity 에디터를 열어 `.meta`가 생성된 상태에서 `scripts/sync-assets.ps1 -Export`를 실행**해야 팀원 간 GUID 참조가 깨지지 않습니다.
6. **한국어 Git 커밋 메시지 고정 원칙**:
   - 모든 `git commit` 및 `git push` 대상 커밋 메시지는 **반드시 한국어(한글)**로 작성해야 합니다. (`feat:`, `fix:`, `docs:`, `refactor:`, `chore:`, `test:` 등 Conventional Commit 접두사 뒤에 한글 요약 필수, 본문 작성 시에도 한국어 유지)
   - 저장소의 `.githooks/commit-msg` 및 `.githooks/pre-push` 훅과 `scripts/harness/check-commit-msg.ps1`로 자동 검증·차단되며, `--no-verify`로 훅을 우회하는 행위를 금지합니다.
   - 최초 클론 및 팀원 셋업 시 반드시 `powershell -ExecutionPolicy Bypass -File scripts/harness/install-git-hooks.ps1`를 실행해 `core.hooksPath=.githooks` 및 UTF-8 커밋 인코딩을 활성화합니다.

---

## 5. 자동화 검증 하네스 (Verification Harness)

코드 변경 후에는 반드시 하네스 검증 스크립트를 실행하여 정합성을 확인합니다:

```powershell
# 1. 메타 파일, 어셈블리, 코드 규칙, 하이브리드 에셋, Git 훅/한국어 커밋 메시지 통합 점검
powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1

# 2. 한국어 Git 커밋/푸시 훅 활성화 (최초 클론 시 1회 실행) 및 커밋 메시지 검증
powershell -ExecutionPolicy Bypass -File scripts/harness/install-git-hooks.ps1
powershell -ExecutionPolicy Bypass -File scripts/harness/check-commit-msg.ps1 -CheckHeadOrUnpushed

# 3. 메타 파일 정합성 전용 검사
powershell -ExecutionPolicy Bypass -File scripts/harness/check-meta.ps1

# 4. 유니티 테스트 실행 (에디터 연동 시)
powershell -ExecutionPolicy Bypass -File scripts/harness/run-tests.ps1

# 5. 대용량 원본·번들 에셋 구글 드라이브 동기화 (경로 보존형 추출/복원)
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Status
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -SetDefaultArchive "구글드라이브경로\ArcherCraftor_Assets.zip"
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Export
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Import -CleanBeforeImport
```

---

## 6. 기획 및 설정 참고 문서
- [게임 기획 및 컨셉 상세 (GameConcept.md)](docs/GameConcept.md)
- [스토리 및 세계관 설정 (Story.md)](docs/Story.md)
- [시스템 아키텍처 상세 (ARCHITECTURE.md)](docs/ARCHITECTURE.md)
- [태스크 로드맵 및 백로그 (TASKS.md)](docs/TASKS.md)

---

## 7. 멀티 에이전트 역할 하네스 (`.agent`)

Git을 통해 팀원 전체가 동일하게 공유하는 **7개 전문 역할 에이전트 번들(`archercraftor-studio`)**이 [`.agent/`](.agent/README.md)에 구성되어 있습니다 (`git pull` 시 자동 적용, 로컬 절대 경로 미사용).

| 번호 | 직무 | Subagent | Skill | 핵심 담당 |
| :---: | :--- | :--- | :--- | :--- |
| 1 | **기획 / 설계** | `game-designer` | `planning-design` | GDD, 전투·제작 밸런스, 스토리, `DD-XX`, `TASKS.md` |
| 2 | **코딩** | `unity-coder` | `unity-coding` | Unity 6 C# 런타임, 어셈블리 경계, 테스트, `verify.ps1` |
| 3 | **디자인** | `art-ui-designer` | `art-ui-design` | 2D 분리 파츠 스프라이트, HUD/조준선 UI, LFS/Drive 에셋 |
| 4 | **이펙트** | `vfx-tech-artist` | `vfx-effects` | URP 셰이더, 화살통 발광, 5속성 VFX, 타격감 |
| 5 | **사운드** | `sound-designer` | `sound-design` | 궁술·5속성 SFX, 5기후 BGM, AudioMixer/풀링, LFS/Drive 오디오 |
| 6 | **배포** | `release-engineer` | `build-release` | 5단계 릴리스 게이트, Windows/Steam 빌드, SteamPipe |
| 7 | **마케팅** | `marketing-strategist` | `game-marketing` | Steam 스토어 카피(한/영), 트레일러, Devlog, Next Fest |

- 사용 및 팀원 온보딩 가이드: [`.agent/README.md`](.agent/README.md)
- 직무 간 표준 인수인계 규약: [`.agent/handoff-protocol.md`](.agent/handoff-protocol.md)


