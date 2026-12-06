---
name: planning-design
description: >-
  Guides game design, system balancing, worldbuilding, item/arrow specification,
  open-issue tracking (DD-XX), and cross-role spec handoffs for ArcherCraftor.
  Use this skill when the user asks to design features, balance combat or crafting
  formulas, write or update GDD/story/item docs, or prepare specs for engineers and artists.
---

# Planning & Game Design Workflow (`planning-design`)

ArcherCraftor의 신규 시스템·화살 기믹·장비·보스·내러티브를 기획하고, 구현 팀(`unity-coder`, `art-ui-designer`, `vfx-tech-artist`)이 바로 착수할 수 있는 스펙으로 문서화하는 표준 런북입니다.

## Step 1: 기존 기획 & 규칙 컨텍스트 로드
작업 전 아래 기준 문서를 먼저 확인하여 기존 규칙과 충돌하지 않도록 합니다.
1. [`docs/GameConcept.md`](../../../../../docs/GameConcept.md) — 듀얼 퀴버, 차징 조준(`120°→0°`), 5종 특수 화살 컨셉
2. [`docs/ItemSystem.md`](../../../../../docs/ItemSystem.md) — 6종 7칸 장비 슬롯, 외형 반영 정책, 5단계 등급
3. [`docs/Story.md`](../../../../../docs/Story.md) — 5그루 축복받은 나무, 5기후 지역, 정화 여정
4. [`docs/DesignDiscussions.md`](../../../../../docs/DesignDiscussions.md) — 현재 미결 안건(`DD-01`~`DD-05`)
5. [`docs/TASKS.md`](../../../../../docs/TASKS.md) — 현재 구현 현황 및 백로그
6. [`rules/combat-mechanics.md`](../../rules/combat-mechanics.md) 및 [`rules/crafting-inventory.md`](../../rules/crafting-inventory.md)

## Step 2: 5대 핵심 정체성 필터 검증
새 기획은 아래 5가지 질문에 모두 "예"로 답할 수 있어야 합니다.
- [ ] **순수 궁술**: 근접 무기(검/창/맨손) 없이 활·화살·대시 카이팅만으로 해결 가능한가?
- [ ] **듀얼 퀴버 조작**: 좌클릭(기본 화살 무한) / 우클릭(특수 화살 소모) / 휠 전환 체계와 일관되는가?
- [ ] **속사 vs 차징 차별화**: Tap($C=0$, $120^\circ$)과 Hold($C=1$, $0^\circ$) 각각의 전술적 가치가 분명한가?
- [ ] **외형 반영 정책**: 활·스카프·화살통 외형 반영과 신발·팔보호구·수호 인장 UI 전용 정책을 지키는가?
- [ ] **오염 vs 정화 톤**: 5기후 및 독기 탄막 대비 정화 테마와 조화되는가?

## Step 3: 스펙 작성 (구현 가능한 정량 명세)
새 기능이나 기믹을 설계할 때는 추상적 묘사 대신 아래 표를 반드시 포함합니다.
1. **파라미터 명세표**: 변수명, 타입, 기본값, 범위(`Range`), 단위(초/미터/도/비율).
2. **상태 전이 / 발동 조건**: 입력 조건, 소모 자원, 쿨다운, 예외(탄약 0발 시 즉석 제작 자동 트리거 등).
3. **수식 & 엣지 케이스**: `Lerp` 구간, 클램핑 범위, 중첩 규칙, 보스/무적 상태 예외.
4. **시각·UI 피드백 요구사항**: 파츠 외형 변화 여부, 화살통/조준선 표시, 필요한 VFX(속사 vs 차징 구분).

## Step 4: 문서 반영 & `DD-XX` 관리
- 확정된 설계는 해당 문서(`GameConcept.md`, `ItemSystem.md`, `Story.md`, `ARCHITECTURE.md`)에 직접 반영합니다.
- 아직 결정이 보류되거나 밸런스 옵션이 갈리는 항목은 `docs/DesignDiscussions.md`에 다음 `DD-XX` ID로 등록합니다.
- 개발 착수가 필요한 항목은 `docs/TASKS.md` 백로그에 체크리스트로 추가합니다.

## Step 5: 다중 직무 인수인계 & 자체 검증
1. [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `unity-coder`, `art-ui-designer`, `vfx-tech-artist` 대상 인수인계 티켓을 작성합니다.
2. **검증**: 수정한 모든 `docs/*.md` 파일에 깨진 상대 링크가 없는지 확인하고, `.agent/plugins/archercraftor-studio/rules/combat-mechanics.md` 및 `crafting-inventory.md`의 수식·명칭과 불일치가 없는지 대조합니다.
