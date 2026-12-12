# archercraftor-studio Plugin

**ArcherCraftor** 팀이 Git으로 공유하는 7개 직무별 전문 에이전트 & 워크플로우 스킬 번들입니다.

## 포함된 구성요소

| 번호 | 직무 | Subagent (`agents/`) | Skill (`skills/`) |
| :---: | :--- | :--- | :--- |
| 1 | 기획 / 설계 | `game-designer` | `planning-design` |
| 2 | 코딩 | `unity-coder` | `unity-coding` |
| 3 | 디자인 | `art-ui-designer` | `art-ui-design` |
| 4 | 이펙트 | `vfx-tech-artist` | `vfx-effects` |
| 5 | 사운드 | `sound-designer` | `sound-design` |
| 6 | 배포 | `release-engineer` | `build-release` |
| 7 | 마케팅 | `marketing-strategist` | `game-marketing` |

- 규칙 세트 (`rules/`):
  - [`rules/AGENTS.md`](./rules/AGENTS.md) — 상시 활성(`always_on`) 7개 역할 라우팅 및 협업 규칙
  - [`rules/coding-standards.md`](./rules/coding-standards.md) — C# 코딩 표준 (`trigger: glob`)
  - [`rules/combat-mechanics.md`](./rules/combat-mechanics.md) — 전투 수식 및 차징 조준 (`trigger: glob`)
  - [`rules/crafting-inventory.md`](./rules/crafting-inventory.md) — 현장 즉석 제작 및 퀴버 (`trigger: glob`)
  - [`rules/audio-standards.md`](./rules/audio-standards.md) — 오디오·SFX·BGM·AudioMixer 및 풀링 (`trigger: glob`)
  - [`rules/isometric-camera-occlusion.md`](./rules/isometric-camera-occlusion.md) — 고정 아이소메트릭·Aim Peek·가슴 높이 Aim Plane·Occlusion Fade (`trigger: glob`)
- 팀 공유 가이드: [`../../README.md`](../../README.md)
- 인수인계 프로토콜: [`../../handoff-protocol.md`](../../handoff-protocol.md)
