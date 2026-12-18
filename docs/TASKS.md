# ArcherCraftor - 작업 현황 및 로드맵 (TASKS.md)

> ArcherCraftor 프로젝트의 하네스 구축 현황, 구현 백로그 및 품질 검증 상태입니다.

---

## 🚦 하네스 및 기반 인프라 (Harness Infrastructure)

- [x] **에이전트 거버넌스 하네스 (Agent Governance)**
  - [x] `AGENTS.md` 루트 지침서 작성 (아키텍처 경계, 금지 패턴, 가드레일)
  - [x] `.agent/plugins/archercraftor-studio/rules/coding-standards.md` C# 코딩 규칙 정의
  - [x] `.agent/plugins/archercraftor-studio/rules/combat-mechanics.md` 전투 수식 및 차징 조준 명세 정의
  - [x] `.agent/plugins/archercraftor-studio/rules/crafting-inventory.md` 현장 즉석 조합 명세 정의
  - [x] `.agent/plugins/archercraftor-studio/rules/audio-standards.md` 오디오·SFX·BGM·AudioMixer 규칙 정의
  - [x] `.agent/plugins/archercraftor-studio/rules/isometric-camera-occlusion.md` 고정 아이소메트릭 시점·Aim Peek·가슴 높이 Aim Plane·Occlusion Fade 규칙 정의
  - [x] `.agent/plugins/archercraftor-studio/` 7개 직무 에이전트·스킬·규칙 통합 하네스 구축 (기획/설계, 코딩, 디자인, 이펙트, 사운드, 배포, 마케팅)
- [x] **어셈블리 정의 및 구조화 (Assembly Definitions)**
  - [x] `Assets/Scripts/ArcherCraftor.Runtime.asmdef` 생성
  - [x] `Assets/Scripts/Editor/ArcherCraftor.Editor.asmdef` 생성
- [x] **유니티 테스트 하네스 (Unity Test Harness)**
  - [x] `Packages/manifest.json` 내 `com.unity.test-framework` 등록
  - [x] `Assets/Tests/Harness/TestHarnessHelper.cs` (테스트 픽스처 & 클린업)
  - [x] `Assets/Tests/EditMode/ArcherCraftor.Tests.EditMode.asmdef` 생성
  - [x] `Assets/Tests/EditMode/HealthTests.cs` (체력/대미지/힐/사망 단위 테스트)
  - [x] `Assets/Tests/EditMode/AimChargeMathTests.cs` (조준각/사거리/스펙 공식 테스트)
  - [x] `Assets/Tests/EditMode/FieldCraftingMathTests.cs` (현장 즉석 제작/인벤토리 테스트)
  - [x] `Assets/Tests/EditMode/IsometricCameraMathTests.cs` (아이소메트릭 회전·가슴 높이 Aim Plane·Aim Peek·WASD 투영·Occlusion Fade 단위 테스트)
  - [x] `Assets/Tests/PlayMode/ArcherCraftor.Tests.PlayMode.asmdef` 생성
  - [x] `Assets/Tests/PlayMode/ArrowFlightPlayModeTests.cs` (투사체 이동 통합 테스트)
- [x] **자동화 검증 스크립트 (Automation Scripts)**
  - [x] `scripts/harness/check-meta.ps1` (.meta 파일 무결성 및 자동 복구 도구)
  - [x] `scripts/harness/verify.ps1` (프로젝트 전역 6단계 하네스 게이트 검증기: `.meta`, `.asmdef`, C# 가드레일[`Update`/`FixedUpdate`/`LateUpdate` 내 `Find*`·할당 물리 쿼리·`.material` 차단 및 `.agent/` 무결성], 테스트 환경, 하이브리드 Git LFS 및 대용량 에셋 차단, Git 훅/한국어 커밋 메시지)
  - [x] `scripts/harness/run-tests.ps1` (배치모드 UTF 테스트 실행기)
  - [x] `scripts/sync-assets.ps1` (대용량 원본·3D·영상·패키지 + `.meta` 쌍 경로 보존형 추출/복원 및 구글 드라이브 동기화 도구)
- [x] **문서화 하네스 (Documentation Harness)**
  - [x] `docs/ARCHITECTURE.md` (아키텍처 계층, 이벤트 시퀀스, 다이어그램)
  - [x] `docs/TASKS.md` (태스크 보드 및 검증 상태)

---

## 🏹 향후 게임플레이 구현 백로그 (Next Up)

- [ ] **1. 현장 즉석 제작(Field Crafting) 런타임 구현**
  - [ ] `FieldCraftingManager.cs` 및 `ArrowRecipeSO.cs` (ScriptableObject 기반 레시피 데이터)
  - [ ] 월드 자원 드롭 및 자석 루팅 컴포넌트 (`PickupResource.cs`)
  - [ ] 마우스 휠 스크롤 탄종 변경 및 듀얼 발사 (`PlayerBow.cs`에 우클릭 조합 연동)
- [ ] **2. 5가지 특수 화살 기믹 런타임 구현**
  - [ ] 충격 화살(Impact): 넉백 및 벽 충돌 기절
  - [ ] 화염 화살(Blast): 착탄 폭발 및 장판 지속 대미지
  - [ ] 서리 화살(Frost): 이동 감속 및 광역 빙결
  - [ ] 번개 화살(Spark): 적 간 연쇄 방전 피해
- [ ] **3. UI / UX 고도화**
  - [ ] 조준선 옆 현재 선택된 특수 화살 아이콘 및 잔여 탄수 인디케이터
  - [ ] 현장 즉석 제작 즉발 피드백 (화살 조합 완료 사운드 및 플로팅 텍스트)
- [ ] **4. 챕터 1 프로토타입 맵 & 보스전 연출**
  - [ ] 1지역 '푸른 시작의 숲' 테마 샌드박스 확장
  - [ ] 중간 보스 (오염된 선임 근위병) 속사 대결 패턴
  - [ ] 1지역 수호신 (폭주한 숲의 수호사슴) 정화 연출
- [x] **5. 고정 아이소메트릭 카메라 & Occlusion Fade 시스템 구현 (`DD-06`)**
  - [x] 고정 아이소메트릭 `Orthographic` 카메라 + Aim Peek 오프셋 유지 (마우스 자유 회전 없음)
  - [x] 가슴 높이(`0.8m` 권장) `Aim Plane` 조준 레이캐스트 통일 및 2D 빌보드 발바닥 피벗·발밑 그림자 적용
  - [x] `OcclusionFadeController` 구현 (`Physics.SphereCastNonAlloc` + `MaterialPropertyBlock`) 및 URP 컷아웃 셰이더(`URP_OcclusionFadeCutout.shader`) 연동
  - [x] 관련 EditMode/PlayMode 테스트 작성 (`IsometricCameraMathTests`, `ArrowFlightPlayModeTests` 내 Occlusion Fade 통합 테스트)

---

## 🎨 다음에 고려할 일 (Next Considerations)

> **전 아트 리소스 2D 통일 원칙**: 현재 고정 아이소메트릭 프로토타입에서 캐릭터와 적은 2D 스프라이트로 적용되었으나, 배경 오브젝트(`Occluder_RuinPillar`, `Occluder_ForestTree`)는 초기 검증용 3D 프리미티브 메시로 배치되어 있습니다. 앞으로 **캐릭터·적뿐만 아니라 배경·건물·나무·기둥·지형 프랍 등 모든 아트 리소스는 2D 스프라이트로 제작**하며, 3D 요소는 공간 좌표(XZ)·물리 콜라이더·시선 가림 판정 볼륨 용도로만 사용합니다.

- [x] **배경/환경 프랍 3D 메시 → 2D 스프라이트 교체**
  - 임시 3D 기둥·나무 메시(`Cube`/`Cylinder`/`Sphere`)를 3D 클레이풍 2D 빌보드 프리팹(`Assets/Prefabs/Prop_ForestTree.prefab`, `Assets/Prefabs/Prop_RuinPillar.prefab` + `Spr_Prop_ForestTree.png`, `Spr_Prop_RuinPillar.png`)으로 대체하고 `ArcherCraftorSceneBuilder.cs` 원클릭 교체 메뉴(`Replace 3D Props with 2D Props in Active Scene`) 연동 완료.
- [x] **2D 스프라이트 전용 Occlusion Fade 셰이더 대응**
  - `SpriteRenderer`의 `_MainTex` 알파 컷아웃·틴트·`flipX`/`flipY`를 지원하고 `MaterialPropertyBlock`(`_OcclusionFade`)으로 4×4 Bayer 디더 컷아웃을 제어하는 `Assets/Shaders/URP_SpriteOcclusionFade.shader` 및 `Assets/Materials/Mat_SpriteOcclusionFade.mat` 적용 완료.
- [x] **2D 빌보드 프랍 앞/뒤 깊이 정렬(Depth / Z-Buffer) 검증**
  - `URP_SpriteOcclusionFade.shader`(`Queue = AlphaTest`, `ZWrite On`, `DepthOnly` 패스)와 `IsometricBillboard` 카메라 정렬 평면 결합으로 `Transparent` 큐 캐릭터·적·투사체와 자연스러운 앞/뒤 깊이 정렬 구조 구축.
- [x] **2D 시각 실루엣 ↔ 3D 충돌/가림 콜라이더 규격 정렬**
  - `Prop_ForestTree.prefab`의 하단 줄기 이동·화살 충돌 콜라이더(`BoxCollider 1.15×1.70×1.15`)와 상단 수관 전용 `CanopyOccluder`(`BoxCollider 3.4×2.3×2.8`, 하단 `Y=1.8m`)를 분리하고, `OcclusionFadeTargetTests.cs` EditMode 테스트 추가.

