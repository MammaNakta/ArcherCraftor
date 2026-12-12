---
name: unity-coding
description: >-
  Guides Unity 6 C# runtime implementation, assembly boundary compliance,
  EditMode/PlayMode test authoring, zero-GC optimization, and harness verification
  for ArcherCraftor. Use this skill when implementing gameplay systems, fixing C#
  bugs, refactoring scripts, or writing Unity tests under Assets/Scripts and Assets/Tests.
---

# Unity C# Coding & Test Workflow (`unity-coding`)

ArcherCraftor의 Unity 6 (`6000.3.22f1`, URP, C# 9.0) 런타임 코드와 자동화 테스트를 아키텍처·성능 가드레일에 맞춰 구현하고 검증하는 표준 런북입니다.

## Step 1: 스펙, 규칙 및 어셈블리 경계 확인
코드 작성 전 아래 파일들을 확인합니다.
1. [`AGENTS.md`](../../../../../AGENTS.md) — 어셈블리 구조 및 골든 룰
2. [`rules/coding-standards.md`](../../rules/coding-standards.md) — 네이밍, 직렬화, 제로 GC, 네임스페이스(`ArcherCraftor.<Module>`)
3. [`rules/combat-mechanics.md`](../../rules/combat-mechanics.md), [`crafting-inventory.md`](../../rules/crafting-inventory.md), [`isometric-camera-occlusion.md`](../../rules/isometric-camera-occlusion.md)
4. [`docs/ARCHITECTURE.md`](../../../../../docs/ARCHITECTURE.md) — 모듈 의존 방향

어셈블리 규칙:
- 런타임: `Assets/Scripts/ArcherCraftor.Runtime.asmdef`
- 에디터 전용: `Assets/Scripts/Editor/ArcherCraftor.Editor.asmdef` (런타임에서 역참조 금지)
- 테스트: `ArcherCraftor.Tests.EditMode`, `ArcherCraftor.Tests.PlayMode`, `ArcherCraftor.Tests.Harness`

## Step 2: 순수 C# 도메인 분리 + EditMode 테스트 우선 작성
1. 계산 수식(조준 각도/사거리, 제작 비용/인벤토리 차감, 대미지/관통 계산, 아이소메트릭 Aim Plane 교차·Aim Peek 오프셋·Occlusion 페이드 보간 등)은 `MonoBehaviour`에서 분리된 순수 C# 클래스/메서드로 작성합니다.
2. `Assets/Tests/EditMode/`에 대응하는 NUnit 단위 테스트(`*Tests.cs`)를 작성해 경계값(`0`, `1`, 음수, 상한 초과)을 검증합니다.
3. 씬·물리·프레임(`Time.deltaTime`) 통합 동작은 `Assets/Tests/PlayMode/`에 작성하고 `TestHarnessHelper`를 재사용합니다.

## Step 3: MonoBehaviour 어댑터 구현 (Zero-GC & Event Decoupling)
구현 시 아래 체크리스트를 준수합니다:
- [ ] 모든 클래스에 `namespace ArcherCraftor.<Module>` 명시
- [ ] `private` / `[SerializeField]` 필드는 `camelCase`(언더스코어 접두사 금지), `[Header]`, `[Tooltip]`, `[Range]` 부여
- [ ] `Awake()`/`Start()`에서 `GetComponent<T>()` 및 물리 버퍼(`Collider[]`, `RaycastHit[]`) 1회 사전 할당
- [ ] `Update()` / `FixedUpdate()` / `LateUpdate()` 내 `new`, `LINQ`, `FindObjectOfType`/`FindFirstObjectByType`/`FindGameObjectWithTag`, 문자열 `+`, 동적 `renderer.material` 접근 절대 금지
- [ ] `Physics.OverlapSphereNonAlloc`, `Physics.RaycastNonAlloc`, `Physics.SphereCastNonAlloc` 등 `NonAlloc` API 사용 및 머티리얼 제어 시 `MaterialPropertyBlock` 사용
- [ ] 고정 아이소메트릭 시점 유지(마우스 카메라 회전 구현 금지), Aim Peek 유지 및 가슴 높이 `Aim Plane` 정합성 준수
- [ ] UI/외부 시스템과는 `System.Action` 이벤트(`OnHealthChanged`, `OnChargeUpdated`, `OnDied` 등)로 디커플링하고 `OnEnable`/`OnDisable`에서 구독/해제 대칭 유지

## Step 4: `.meta` 정합성 & 하네스 게이트 검증 (필수)
1. `Assets/` 아래 새 스크립트/폴더를 생성했으면 `.meta` 파일 존재를 확인합니다:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/harness/check-meta.ps1
   ```
   (누락된 경우 `-FixMissing` 사용 후 Unity GUID 정합성 확인)
2. 프로젝트 통합 하네스 검증을 실행해 **종료 코드 0 (`[PASS]`)**을 확인합니다:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1
   ```
3. Unity 에디터/테스트 실행이 가능한 환경이면 단위/통합 테스트도 실행합니다:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/harness/run-tests.ps1
   ```

## Step 5: 완료 보고 & 인수인계
- 변경된 파일, 추가된 테스트, `verify.ps1` 및 `run-tests.ps1` 실제 실행 결과를 정직하게 보고합니다.
- 이펙트 연동이나 씬 반영이 필요하면 [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `vfx-tech-artist` / `release-engineer`에 전달합니다.
