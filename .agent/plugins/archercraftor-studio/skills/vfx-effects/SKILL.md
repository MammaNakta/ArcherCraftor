---
name: vfx-effects
description: >-
  Guides URP shaders, quiver elemental glow, 5-special-arrow tap/charge VFX,
  purification visuals, object pooling, and game-feel optimization for
  ArcherCraftor. Use this skill when designing or implementing particles,
  trails, materials, hitstop, or shader effects.
---

# VFX, Shaders & Game-Feel Workflow (`vfx-effects`)

ArcherCraftor의 URP 기반 이펙트, 셰이더, 화살통 속성 발광, 5종 특수 화살 속사/차징 시각 연출 및 타격감을 성능 저하 없이 구현·검증하는 표준 런북입니다.

## Step 1: 기존 VFX/렌더링 구조 파악
1. [`docs/GameConcept.md`](../../../../../docs/GameConcept.md) — 화살통 발광, 5종 특수 화살 기믹, 오염 vs 정화 대비
2. [`Assets/Scripts/Combat/ImpactEffect.cs`](../../../../../Assets/Scripts/Combat/ImpactEffect.cs) — 기존 착탄 이펙트 수명/트리거 패턴
3. [`Assets/Scripts/Vision/FieldOfView.cs`](../../../../../Assets/Scripts/Vision/FieldOfView.cs) — 《Duckov》식 FOV 원뿔 메시/시야 마스킹과의 렌더 조화 확인
4. [`rules/isometric-camera-occlusion.md`](../../rules/isometric-camera-occlusion.md) — 고정 아이소메트릭 발밑 그림자 및 가림 오브젝트 Occlusion Fade 컷아웃 규격 확인

## Step 2: 3대 시그니처 VFX 설계 체크리스트
새 이펙트나 머티리얼을 제작할 때 아래 기준을 적용합니다.
1. **화살통 속성 발광**:
   - 탄종 전환 시 등 뒤 화살통 깃털/룬 Emission 컬러를 `MaterialPropertyBlock`으로 즉시 전환.
2. **5종 특수 화살 속사(Tap) vs 차징(Hold) 시각 계층 분리**:
   - **충격(Impact)**: Tap(단발 압축 링) vs Hold(벽 충돌 방사형 스턴 파동)
   - **화염(Blast)**: Tap(소형 불꽃) vs Hold(대형 폭발 + 지속 화염 장판)
   - **서리(Frost)**: Tap(냉기 스파크 + 슬로우 오라) vs Hold(광역 빙결 결정 폭발)
   - **번개(Spark)**: Tap(적 간 연쇄 아크) vs Hold(상공 낙뢰 기둥 + 감전 링)
   - **독성(Toxic)**: Tap(관통 잔류 독안개) vs Hold(지속 방깎 부식 구름)
3. **오염 vs 정화 & 타격감**:
   - 적 독기 탄막(어두운 적/흑/자주 계열)과 플레이어 정화 화살(명도 높은 청록/백금/속성 빛)이 겹쳐도 적 탄막 윤곽이 묻히지 않도록 알파/블룸 상한을 제어합니다.
   - 완충 적중/보스 정화 시 절제된 히트스톱(0.02~0.05s)과 미세 카메라 임펄스를 조합합니다.
4. **고정 아이소메트릭 가림 컷아웃(Occlusion Fade) & 발밑 그림자**:
   - 건물·나무·지붕 등 가림 오브젝트(`Occluder`)용 URP 디더/알파 컷아웃 셰이더를 `MaterialPropertyBlock`으로 제어해 최소 알파 `0.20~0.35` 범위로 부드럽게 페이드합니다.
   - 캐릭터/적 발밑 그림자(Blob Shadow)를 유지해 2.5D 시차를 보완합니다.

## Step 3: 오브젝트 풀링 & Zero-GC 구현 규칙
- [ ] `Update()` / `FixedUpdate()` / `LateUpdate()` 내 `renderer.material` 직접 수정 금지(`MaterialPropertyBlock` 사용)
- [ ] 풀 반납/재스폰 시 `ParticleSystem.Clear(true)` / `TrailRenderer.Clear()` 호출로 잔상 꼬임 방지
- [ ] `Update()` / `FixedUpdate()` 내 `new`, `LINQ`, `Find*` 금지
- [ ] 텍스처 에셋은 20MB 이하 Git LFS 규격(`.png`, `.tga`) 및 1:1 `.meta` 준수

## Step 4: 검증 (필수)
1. `.meta` 및 코드/에셋 가드레일을 검증합니다:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1
   ```
2. Unity 에디터/플레이모드에서 1) 풀링 10회 이상 반복 발사 시 잔상 아티팩트 없음, 2) FOV 시야 경계 및 적 탄막 가독성 저해 없음을 확인합니다.

## Step 5: 인수인계
- 새로 만든 VFX 프리팹 경로, `MaterialPropertyBlock` 프로퍼티 이름, 구독할 이벤트 시그니처(`Action<Vector3, float>` 등)를 [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `unity-coder` 및 `marketing-strategist`(캡처 포인트 안내)에 전달합니다.
