# ArcherCraftor 역할 간 표준 인수인계 프로토콜 (Handoff Protocol)

여러 직무가 엮인 기능 개발·에셋 제작·출시·홍보 작업 시 누락이나 규칙 위반 없이 다음 담당 에이전트로 작업을 넘기기 위한 표준 계약서입니다.

---

## 1. 전체 라이프사이클 흐름

```text
[1. 기획/설계: game-designer]
        │  확정 스펙 (GDD / ItemSystem / TASKS.md)
        ├──────────────┬──────────────┬──────────────┐
        ▼              ▼              ▼              ▼
[3. 디자인:     [4. 이펙트:    [5. 사운드:    [2. 코딩:
 art-ui-         vfx-tech-      sound-         unity-
 designer]       artist]        designer]      coder]
 2D 파츠/UI      URP 셰이더/    SFX/BGM/       순수 C#/
 /에셋           VFX            AudioMixer     테스트
        └──────────────┴──────────────┴──────────────┘
                            │  verify.ps1 + 테스트 통과
                            ▼
                [6. 배포: release-engineer]
                 빌드/SteamPipe/체인지로그
                            │  빌드 검증 완료 + 실제 구현 상태 확정
                            ▼
                [7. 마케팅: marketing-strategist]
                 스토어/트레일러/Devlog/캠페인
```

---

## 2. 역할별 입출력 계약 (Input → Output → Gate)

| 단계 | 담당 에이전트 | 필수 입력 (Input) | 필수 산출물 (Output) | 완료 게이트 (Verification Gate) | 다음 담당 |
| :---: | :--- | :--- | :--- | :--- | :--- |
| **1** | `game-designer` | 유저 요구사항, 기존 `docs/*.md` | 갱신된 기획 문서(`GameConcept.md`, `ItemSystem.md` 등), 미결 안건(`DD-XX`), `TASKS.md` 체크리스트, 수치/기믹 테이블 | 순수 궁술 원칙·듀얼 퀴버·기존 수식과 충돌 없음 | `unity-coder`, `art-ui-designer`, `vfx-tech-artist`, `sound-designer` |
| **2** | `unity-coder` | 확정 기획 스펙, `.agent/plugins/archercraftor-studio/rules/*.md`, `docs/ARCHITECTURE.md` | 어셈블리 경계 준수 C# 코드, 순수 C# 도메인 로직 + EditMode/PlayMode 테스트, `.meta` 파일 | `scripts/harness/verify.ps1` PASS + 관련 테스트 통과 + `Update()` GC 할당 0건 | `vfx-tech-artist`, `sound-designer`, `release-engineer` |
| **3** | `art-ui-designer` | 기획 스펙(외형/UI 정책), `ItemSystem.md` 슬롯 규격 | 2D 분리 파츠(몸체/활&손/화살통) 또는 UI 레이아웃·아이콘, 에셋 배치(LFS vs Drive) | Unity `.meta` 1:1 일치 + `verify.ps1` Gate 5(LFS/Drive 분리) PASS | `unity-coder`, `vfx-tech-artist`, `marketing-strategist` |
| **4** | `vfx-tech-artist` | 기획 기믹 명세, 아트 파츠, `Combat`/`Player` 이벤트 훅 | URP 머티리얼/셰이더, VFX 프리팹(풀링 호환), 속성별 컬러/파티클/히트스톱 스펙 | `verify.ps1` PASS + 프레임 드랍 없는 풀링 구조 + 5속성/오염-정화 시인성 확보 | `unity-coder`, `sound-designer`, `release-engineer`, `marketing-strategist` |
| **5** | `sound-designer` | 기획 기믹 명세, VFX 타이밍, `Combat`/`Player`/`Crafting` 이벤트 훅 | 사운드 큐 시트, 5-Bus `AudioMixer`, 풀링/보이스 제한 `ArcherCraftor.Audio` 스크립트, 오디오 에셋(LFS/Drive) | `verify.ps1` PASS + AudioSource 풀링·동시 발음 제한 준수 + `.meta` 1:1 일치 | `unity-coder`, `vfx-tech-artist`, `release-engineer`, `marketing-strategist` |
| **6** | `release-engineer` | 머지 완료 브랜치, `TASKS.md` 구현 현황, 빌드 타겟(Demo/Release) | 5단계 게이트 검증 리포트, SteamPipe/Windows 빌드 체크리스트, 버전/체인지로그 | `verify.ps1` PASS + `run-tests.ps1` PASS + `sync-assets.ps1 -Status` 클린 + 시크릿 누출 0건 | `marketing-strategist` |
| **7** | `marketing-strategist` | 실제 구현 현황(`TASKS.md`), 릴리스 노트, 인게임 캡처/아트 브리프 | `docs/marketing/` 스토어 카피(한/영), 트레일러 샷리스트, 숏폼 훅, Devlog | 모든 문구가 `TASKS.md` 기준 실제 구현 사실과 일치 (미구현 기능 과장 금지) | `art-ui-designer`(캡슐/배너 요청), `sound-designer`(트레일러 오디오 큐), `game-designer`(피드백 반영) |

---

## 3. 경량 인수인계 티켓 템플릿

한 에이전트가 작업을 마치고 다음 에이전트로 넘길 때(또는 코디네이터가 서브에이전트에 위임할 때) 아래 형식으로 핵심 맥락만 간결하게 전달합니다.

```markdown
### [Handoff] <작업 제목>
- **From**: `<현재 에이전트>` → **To**: `<다음 에이전트>`
- **목표 (Goal)**: <달성하려는 결과 1~2문장>
- **확정 기준 문서 (Source of Truth)**:
  - `<상대경로/문서.md#섹션>`
- **완료된 산출물 (Deliverables)**:
  - `<수정/생성된 파일 상대경로 및 핵심 변경 요약>`
- **검증 결과 (Verification)**:
  - `<실행한 명령어 및 결과, 미실행 시 사유>`
- **다음 담당 요청사항 & 주의점 (Action Items & Constraints)**:
  - <구체적으로 구현/제작/검증해야 할 항목과 준수할 제약>
```
