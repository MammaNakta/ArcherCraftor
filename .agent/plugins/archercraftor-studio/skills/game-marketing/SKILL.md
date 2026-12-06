---
name: game-marketing
description: >-
  Guides Steam store copywriting (KR/EN), USP positioning, trailer shot-lists,
  short-form GIF/video hooks, devlogs, and Next Fest/community launch campaigns
  for ArcherCraftor. Use this skill when creating marketing copy, store assets
  briefs, launch plans, or community updates under docs/marketing/.
---

# Game Marketing & Store Launch Workflow (`game-marketing`)

ArcherCraftor의 핵심 게임성을 Steam 타겟 유저에게 매력적이고 정직하게 전달하기 위한 마케팅 산출물 제작 런북입니다.

## Step 1: 실제 구현 현황 및 USP 팩트체크 (필수 선행)
홍보 문구를 작성하기 전 반드시 아래 문서를 대조해 **구현 완료 기능 vs 개발 중 기능**을 구분합니다.
1. [`docs/TASKS.md`](../../../../../docs/TASKS.md) — 현재 실제 구현 상태 (`[x]` vs `[ ]`)
2. [`docs/GameConcept.md`](../../../../../docs/GameConcept.md) — 3대 핵심 USP(120°→0° 차징 조준, 듀얼 퀴버 & 현장 즉석 제작, 순수 궁술 카이팅 & Verlet 스카프)
3. [`docs/Story.md`](../../../../../docs/Story.md) — 5그루 축복받은 나무와 정화 여정 시놉시스
4. [`docs/ItemSystem.md`](../../../../../docs/ItemSystem.md) — 모듈형 장비 외형 & 빌드 다양성

**정직성 원칙**: 미구현(`TASKS.md` 미체크)이나 논의 중(`DD-XX`)인 요소는 "현재 플레이 가능"으로 쓰지 말고, 로드맵/개발 예정 문맥으로 명확히 분리 표기합니다.

## Step 2: 핵심 포지셔닝 & 키워드 정렬
- **한 줄 피치 (Hook)**: *《Escape from Duckov》의 시야각 긴장감 위에 120°→0° 차징 궁술과 전투 중 즉석 화살 조합을 결합한 탑다운 전술 아처 액션.*
- **주요 태그**: `Top-Down Shooter`, `Action Roguelike / Bullet Hell`, `Archery`, `Crafting`, `2D`, `Indie`, `Tactical`
- **핵심 용어 한/영 통일**:
  - 듀얼 퀴버 (`Dual Quiver`)
  - 현장 즉석 제작 (`Field Quick-Crafting`)
  - 차징 조준 각도 (`120° to 0° Tactical Charge Aim`)
  - 순수 궁술 카이팅 (`Pure Archery Kiting`)

## Step 3: 산출물별 제작 규격 (`docs/marketing/`)
요청에 따라 `docs/marketing/` 하위에 아래 규격으로 문서를 작성합니다.
1. **Steam 스토어 페이지 카피 (`steam-store-copy.md`)**:
   - **짧은 설명(Short Description)**: 한국어 180~250자 / 영어 250~300자 이내(핵심 루프 1문장 + 차별점 1문장).
   - **긴 설명(About This Game)**: 3~4개 스캐닝 가능한 섹션(체크리스트·GIF 삽입 슬롯 `[GIF: 120°→0° 차징 스나이핑]` 명시) + 시놉시스 요약.
2. **트레일러 & 숏폼 콘티 (`trailer-storyboard.md`)**:
   - **0~5초 훅**: 로고 없이 즉시 전투 하이라이트(Verlet 스카프 대시 회피 → 0° 완충 저격 관통 → 특수 화살 폭발).
   - 타임코드별 화면 지시, UI/자막 카피, 사운드 큐.
3. **Devlog / Steam Next Fest 캠페인 (`campaign-plan.md`)**:
   - 데모 공개 전/중/후 일정, 위시리스트 CTA, 커뮤니티 피드백 질문지.

## Step 4: 시각 에셋 브리프 인수인계 & 자체 검증
1. Steam 캡슐 아트(Header/Small/Main/Vertical Capsule), 스크린샷 프레임, 트레일러용 이펙트 강조가 필요하면 [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `art-ui-designer` 및 `vfx-tech-artist`에 요청 브리프를 작성합니다.
2. **최종 체크리스트**:
   - [ ] `docs/TASKS.md` 기준 과장/허위 피처 표기 0건
   - [ ] 한/영 핵심 게임 용어 일관성 유지
   - [ ] Steam 짧은 설명 길이 및 5초 훅 규칙 준수
