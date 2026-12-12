---
name: art-ui-design
description: >-
  Guides 2D split-parts character/bow/quiver art specifications, diegetic
  reticle and HUD/equipment UI layouts, 5-climate palettes, and hybrid Git LFS vs
  Google Drive asset management for ArcherCraftor. Use this skill when designing
  or importing sprites, UI icons/layouts, Steam capsule briefs, or syncing heavy art assets.
---

# 2D Art, UI/UX & Asset Pipeline Workflow (`art-ui-design`)

ArcherCraftor의 『엔터 더 건전』 스타일 2D 분리 파츠 아트, 다이제틱 UI/UX, 그리고 하이브리드 에셋 관리(Git LFS + Google Drive)를 일관되게 운영하는 표준 런북입니다.

## Step 1: 기획 요구사항 & 외형 정책 확인
1. [`docs/GameConcept.md`](../../../../../docs/GameConcept.md) — 2D 분리 파츠, 화살통 속성 발광, $120^\circ \rightarrow 0^\circ$ 조준선
2. [`docs/ItemSystem.md`](../../../../../docs/ItemSystem.md) — 6종 장비 외형 반영 정책 & 5단계 등급 색상
3. [`docs/Story.md`](../../../../../docs/Story.md) — 5가지 기후(숲/화산/설원/폭풍/늪지) 비주얼 테마

외형 반영 정책 체크:
- **인게임 캐릭터 파츠 반영**: 활(Bow), 화살통(Quiver)
- **장비창 UI 아이콘·툴팁 전용**: 스카프/머플러(Scarf), 신발(Boots), 팔보호구(Bracer), 수호 인장(Guardian Seal)

## Step 2: 2D 스프라이트 & UI 규격 정의
새 파츠/UI를 설계·제작할 때 아래 규격을 명시합니다.
1. **캐릭터/장비 파츠 및 아이소메트릭 프랍**:
   - 몸체 시트(4~8방향 이동·대시) vs 활&손 파츠(360° 독립 회전용 별도 앵커/피벗) 분리.
   - 기준 PPU(Pixels Per Unit), 셀 크기(예: 32x32 / 64x64), **발바닥 중앙(Bottom-Center) 피벗** 및 발밑 그림자(Blob Shadow) 규격, 동적 `SortingOrder` 규칙(전방 조준 시 활이 몸체 앞, 후방 조준 시 뒤).
   - 고정 아이소메트릭 시점 기준 배경·건물·나무의 앞면 실루엣과 가림 컷아웃(`Occlusion Fade`) 대상 상부 `Occluder` 파츠 분리 규격 명시.
2. **조준선(Reticle) & HUD**:
   - $120^\circ \rightarrow 0^\circ$ 부채꼴 수축, 사거리 링, 선택된 특수 화살 미니 아이콘 & 잔탄 수 표시가 탄막 배경 위에서도 가독성을 유지하는 대비 확보.
   - 5종 특수 화살 색상 코드(`충격`, `화염`, `서리`, `번개`, `독성`)를 화살통 발광과 조준선 UI에 동일하게 매핑.
   - 5단계 등급 컬러 토큰(`일반 #B0B8C1`, 고급, 희귀, 영웅, 전설) 일관 적용.

## Step 3: 하이브리드 에셋 저장소 분기 (Git LFS vs Google Drive)
GitHub 무료 플랜 **Git LFS 월 10 GiB 한도**를 지키기 위해 파일 성격에 따라 배치 경로를 엄격히 나눕니다:

| 파일 성격 | 확장자 예시 | 관리 방식 | 가드레일 |
| :--- | :--- | :--- | :--- |
| 인게임 실사용 2D 에셋 | `.png`, `.jpg`, `.tga`, `.webp`, `.svg`, `.ttf`, `.otf` | **Git LFS** (`.gitattributes`) | 파일당 **20 MB 이하** 유지 |
| 작업 원본 & 외부 번들 | `.psd`, `.psb`, `.aseprite`, `.ase`, `.clip`, `.ai`, `.tif`, `.fbx`, `Assets/ExternalAssets/` | **Google Drive** (`scripts/sync-assets.ps1`) | `.gitignore` 제외, Git 커밋 금지 |

## Step 4: 동기화 & 하네스 검증 (필수)
1. Google Drive 대상 원본 에셋을 추가/수정한 경우:
   - **반드시 Unity 에디터를 열어 `.meta` 파일이 생성된 뒤** 아래 명령으로 동기화 상태를 점검하고 추출합니다:
     ```powershell
     powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Status
     powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Export
     ```
2. Git LFS / `.meta` 정합성 검증을 실행합니다:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1
   ```
   - Gate 1(`.meta` 1:1 일치)과 Gate 5(LFS 추적 및 Drive 전용 확장자 차단) 모두 `[PASS]`를 확인합니다.

## Step 5: 인수인계
- 완성된 스프라이트/UI 프리팹 규격, 피벗, 컬러 토큰, 필요한 애니메이션/이벤트 훅을 [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `unity-coder` 및 `vfx-tech-artist`에 전달합니다.
