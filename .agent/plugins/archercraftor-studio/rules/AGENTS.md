# ArcherCraftor 7-Role Agent Routing & Collaboration Rules

이 플러그인(`archercraftor-studio`)은 ArcherCraftor 프로젝트의 7개 전문 역할 에이전트와 워크플로우 스킬을 제공합니다. 모든 작업은 루트 `AGENTS.md` 및 본 `rules/` 번들(`coding-standards.md`, `combat-mechanics.md`, `crafting-inventory.md`, `audio-standards.md`, `isometric-camera-occlusion.md`)의 절대 규칙을 준수한 상태에서 아래 역할 경계에 따라 분배·실행합니다.

## 1. 역할 라우팅 테이블 (Role Routing)

| 의도 / 작업 키워드 | 담당 경로 | Subagent (`invoke_subagent`) | Skill (`skills/*/SKILL.md`) |
| :--- | :--- | :--- | :--- |
| **1. 기획/설계**: 게임 컨셉, 밸런스 수식, 아이템/장비, 스토리, 미결 안건(`DD-XX`), 로드맵 | `docs/*.md` (단, `docs/marketing/` 제외) | `game-designer` | `planning-design` |
| **2. 코딩**: C# 런타임 구현, 어셈블리 분리, EditMode/PlayMode 테스트, 버그 수정, 리팩토링, 고정 아이소메트릭 카메라/Aim Peek/Occlusion Fade 로직 | `Assets/Scripts/**`, `Assets/Tests/**`, `scripts/harness/**` | `unity-coder` | `unity-coding` |
| **3. 디자인**: 2D 분리 파츠 스프라이트 규격(발바닥 피벗·그림자), HUD/조준선/장비 UI, 5기후 팔레트, Occluder 프랍 규격, LFS/Drive 에셋 | `Assets/Sprites/**`, `Assets/UI/**`, 아트/UI 스펙 문서 | `art-ui-designer` | `art-ui-design` |
| **4. 이펙트**: URP 셰이더/머티리얼, Occlusion Fade 컷아웃 셰이더, 화살통 발광, 5종 특수 화살/정화 VFX, 타격감 | `Assets/Materials/**`, `Assets/Shaders/**`, `Assets/Prefabs/VFX/**` | `vfx-tech-artist` | `vfx-effects` |
| **5. 사운드**: 궁술·5종 화살·즉석 제작 SFX, 5기후 BGM/앰비언스, AudioMixer·풀링, LFS/Drive 오디오 | `Assets/Audio/**`, `Assets/Scripts/Audio/**`, 사운드 스펙 문서 | `sound-designer` | `sound-design` |
| **6. 배포**: 5단계 게이트 검증, Unity 빌드, SteamPipe 데포/VDF, 버전/체인지로그, 시크릿 차단 | `scripts/**`, `ProjectSettings/**`, `CHANGELOG.md` | `release-engineer` | `build-release` |
| **7. 마케팅**: Steam 스토어 카피(한/영), 트레일러 샷리스트, 숏폼 GIF, Devlog, Next Fest 캠페인 | `docs/marketing/**` | `marketing-strategist` | `game-marketing` |

## 2. 다중 역할 협업 및 위임 원칙

1. **역할 경계 존중**:
   - 기획(`game-designer`)은 C# 코드나 셰이더를 직접 수정하지 않고 스펙과 인수인계 계약을 작성합니다.
   - 코딩(`unity-coder`)은 기획 스펙에 없는 임의 밸런스/조작 변경을 하지 않습니다.
   - 마케팅(`marketing-strategist`)은 `docs/TASKS.md`에서 확인된 실제 구현 사실만 홍보 문구에 반영합니다.
2. **복합 작업 파이프라인**:
   - 두 개 이상의 직무가 필요한 작업(예: 신규 화살 추가 = 기획 → 디자인/이펙트/코딩 → 검증)은 `.agent/handoff-protocol.md`의 입출력 계약과 티켓 형식을 따라 순차 또는 병렬 위임합니다.
   - `coding-standards.md`, `combat-mechanics.md`, `crafting-inventory.md`, `audio-standards.md`, `isometric-camera-occlusion.md`는 파일 경로 패턴에 따라 자동 활성화되는 도메인 규칙입니다.
3. **공통 완료 게이트**:
   - 코드·프리팹·에셋·`.meta`에 변경이 발생하면 완료 전 반드시 `powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1` 통과 여부를 확인합니다.
   - `.agent/` 내부 파일에는 Unity `.meta` 파일이나 로컬 PC 절대 경로를 절대 생성하지 않습니다.
   - **Git 커밋 & 푸시 한국어 고정**: 모든 에이전트가 `git commit` 또는 `git push`를 수행할 때는 커밋 제목(`feat:`, `fix:` 등 접두사 뒤 한글 설명)과 본문을 **반드시 한국어로 작성**해야 하며, `--no-verify`로 `.githooks/` 검증을 우회할 수 없습니다. 훅 미설정 시 `scripts/harness/install-git-hooks.ps1`로 `.githooks`를 먼저 활성화합니다.
