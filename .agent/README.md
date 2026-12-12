# ArcherCraftor 7-Role Agent Harness (`.agent/`)

ArcherCraftor 프로젝트의 전체 개발·출시 라이프사이클을 담당하는 **팀 공유용 7개 전문 역할 에이전트 하네스**입니다.  
Antigravity 워크스페이스 플러그인(`archercraftor-studio`) 구조로 패키징되어 있으며, Git 저장소에 포함되어 팀원 누구나 `git pull` 즉시 동일한 에이전트·스킬·규칙을 사용할 수 있습니다.

---

## 1. 7개 전문 역할 구성

| 번호 | 역할 | Subagent (`name`) | Skill (`name`) | 주요 담당 영역 |
| :---: | :--- | :--- | :--- | :--- |
| **1** | **기획 / 설계** | `game-designer` | `planning-design` | GDD, 전투·제작 밸런스, 스토리/세계관, 미결 안건(`DD-XX`), 태스크 로드맵 |
| **2** | **코딩** | `unity-coder` | `unity-coding` | Unity 6 C# 런타임, 어셈블리 경계, EditMode/PlayMode 테스트, 하네스 검증 |
| **3** | **디자인** | `art-ui-designer` | `art-ui-design` | 2D 분리 파츠 스프라이트 규격, HUD/크로스헤어 UI, 하이브리드 에셋(LFS/Drive) 관리 |
| **4** | **이펙트** | `vfx-tech-artist` | `vfx-effects` | URP 셰이더, 화살통 발광, 5종 특수 화살/정화 VFX 및 풀링 최적화 |
| **5** | **사운드** | `sound-designer` | `sound-design` | 궁술·5종 화살·즉석 제작 SFX, 5기후 BGM/앰비언스, AudioMixer/풀링, LFS/Drive 오디오 |
| **6** | **배포** | `release-engineer` | `build-release` | 5단계 릴리스 게이트, Windows/Steam 빌드, SteamPipe 데포 설정, 체인지로그 |
| **7** | **마케팅** | `marketing-strategist` | `game-marketing` | Steam 스토어 카피(한/영), 트레일러 콘티, 숏폼 훅, Devlog, Next Fest 캠페인 |

---

## 2. 디렉토리 구조

```text
.agent/
├── README.md                                  # 팀 공유 및 사용 가이드 (본 문서)
├── handoff-protocol.md                        # 역할 간 표준 인수인계 계약 및 티켓 템플릿
└── plugins/
    └── archercraftor-studio/
        ├── plugin.json                        # Antigravity 워크스페이스 플러그인 매니페스트
        ├── README.md                          # 플러그인 요약 문서
        ├── rules/
        │   ├── AGENTS.md                      # 상시 활성(always_on) 역할 라우팅 및 협업 규칙
        │   ├── coding-standards.md            # C# 코딩 표준 및 네임스페이스 규칙 (glob)
        │   ├── combat-mechanics.md            # 전투 수식 및 차징 조준 규칙 (glob)
        │   ├── crafting-inventory.md          # 현장 즉석 제작 및 퀴버 규칙 (glob)
        │   ├── audio-standards.md             # 오디오·SFX·BGM·AudioMixer 규칙 (glob)
        │   └── isometric-camera-occlusion.md  # 고정 아이소메트릭·Aim Peek·Occlusion Fade 규칙 (glob)
        ├── agents/
        │   ├── game-designer.md               # 1. 기획/설계 서브에이전트
        │   ├── unity-coder.md                 # 2. 코딩 서브에이전트
        │   ├── art-ui-designer.md             # 3. 디자인 서브에이전트
        │   ├── vfx-tech-artist.md             # 4. 이펙트 서브에이전트
        │   ├── sound-designer.md              # 5. 사운드 서브에이전트
        │   ├── release-engineer.md            # 6. 배포 서브에이전트
        │   └── marketing-strategist.md        # 7. 마케팅 서브에이전트
        └── skills/
            ├── planning-design/SKILL.md       # 1. 기획/설계 워크플로우 런북
            ├── unity-coding/SKILL.md          # 2. 코딩 워크플로우 런북
            ├── art-ui-design/SKILL.md         # 3. 디자인/에셋 파이프라인 런북
            ├── vfx-effects/SKILL.md           # 4. 이펙트/셰이더/게임필 런북
            ├── sound-design/SKILL.md          # 5. 사운드/BGM/오디오 믹싱 런북
            ├── build-release/SKILL.md         # 6. 빌드/Steam 배포 런북
            └── game-marketing/SKILL.md        # 7. 스토어/트레일러/커뮤니티 마케팅 런북
```

---

## 3. 팀원 공유 및 온보딩 가이드

### 3.1. 자동 동기화 원칙 (Zero Local Path)
- `.agent/` 폴더 전체는 `.gitignore`에 제외되지 않고 **Git으로 직접 추적**됩니다.
- 모든 설정 파일에는 로컬 PC 절대 경로(`D:\...`, `C:\Users\...`)를 포함하지 않으며, 저장소 루트 기준 상대 경로만 사용합니다.
- 팀원은 저장소를 `git clone` 또는 `git pull` 한 뒤 Antigravity로 워크스페이스를 열면 `archercraftor-studio` 플러그인이 자동 인식됩니다.
- 최초 클론 후 아래 명령을 1회 실행해 팀 공유 `.githooks`(한국어 커밋/푸시 강제 + Git LFS 훅)와 UTF-8 커밋 템플릿(`.gitmessage`)을 활성화합니다:
  ```powershell
  powershell -ExecutionPolicy Bypass -File scripts/harness/install-git-hooks.ps1
  ```

### 3.2. 역할 호출 방법
1. **자연어 자동 라우팅**: `rules/AGENTS.md`의 라우팅 테이블에 따라 요청 의도에 맞는 서브에이전트와 스킬이 자동으로 선택됩니다.
   - 예: *"화염 화살 장판 기믹을 기획하고 스펙을 써줘"* → `game-designer` + `planning-design`
   - 예: *"새 5종 화살 투사체 로직을 구현하고 테스트까지 돌려줘"* → `unity-coder` + `unity-coding`
2. **역할 명시 호출**: 특정 에이전트를 직접 지목해 위임할 수 있습니다.
   - 예: *"`vfx-tech-artist` 에이전트로 서리 화살 차징 빙결 이펙트 스펙과 프리팹 구조 잡아줘"*
   - 예: *"`sound-designer` 에이전트로 활 차징·5종 특수 화살·즉석 제작 SFX 큐 시트와 AudioMixer 버스 구조 잡아줘"*
3. **다중 역할 파이프라인**: 신규 기능 구현부터 출시 홍보까지 이어질 때는 [handoff-protocol.md](./handoff-protocol.md)에 따라 순차·병렬 인수인계를 수행합니다.

### 3.3. 타 AI 코딩 도구(Cursor, Claude Code 등) 병행 사용 시
- 팀원이 Cursor나 Claude Code를 함께 사용하는 경우에도 동일한 규칙과 역할 프롬프트를 재사용할 수 있습니다:
  - 공통 프로젝트 규칙: 루트 [`AGENTS.md`](../AGENTS.md) 및 [`.agent/plugins/archercraftor-studio/rules/`](./plugins/archercraftor-studio/rules/)
  - 역할별 시스템 프롬프트: `.agent/plugins/archercraftor-studio/agents/*.md`
  - 절차적 런북: `.agent/plugins/archercraftor-studio/skills/*/SKILL.md`

### 3.4. 하네스 수정 및 PR 규칙
- 역할 정의나 스킬을 개선할 때는 반드시 브랜치/PR을 통해 팀과 합의하고, 커밋 메시지는 한국어로 작성하며 수정 후 아래 검증을 실행합니다:
  ```powershell
  powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1
  ```
- **주의**: `.agent/` 디렉토리 내부에는 Unity `.meta` 파일을 생성하지 마십시오 (`.meta` 무결성 검사는 `Assets/` 하위만 대상입니다).

---

## 4. 루트 `AGENTS.md` 및 단일 통합 하네스 계층

- **루트 [`AGENTS.md`](../AGENTS.md)**: 프로젝트 정체성, 핵심 조작 원칙, 어셈블리 경계, GC/네이밍 가드레일, 하이브리드 에셋 원칙을 규정하는 **최상위 헌법**입니다.
- **[`.agent/plugins/archercraftor-studio/`](./plugins/archercraftor-studio/README.md)** (단일 통합 플러그인 루트):
  - `rules/AGENTS.md` — 상시 활성(`always_on`) 7개 역할 라우팅 및 협업 규칙
  - `rules/coding-standards.md` — C# 코딩 표준 및 네임스페이스 규칙 (`trigger: glob`)
  - `rules/combat-mechanics.md` — 조준 부채꼴(`120° → 0°`), 사거리, 탄속/대미지 수식 (`trigger: glob`)
  - `rules/crafting-inventory.md` — 기본/특수 화살 탄약 및 즉석 제작 레시피 규칙 (`trigger: glob`)
  - `rules/audio-standards.md` — 오디오·SFX·BGM·AudioMixer 및 풀링 규칙 (`trigger: glob`)
  - `rules/isometric-camera-occlusion.md` — 고정 아이소메트릭 시점, Aim Peek, 가슴 높이 Aim Plane 및 Occlusion Fade 규칙 (`trigger: glob`)
  - `agents/*.md` & `skills/*/SKILL.md` — 위 규칙들을 준수하며 동작하는 7개 직무별 전문 에이전트 및 워크플로우 런북
