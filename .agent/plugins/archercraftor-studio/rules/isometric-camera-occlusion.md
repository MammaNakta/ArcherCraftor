---
trigger: glob
description: ArcherCraftor 고정 아이소메트릭 시점, Aim Peek, 가슴 높이 조준 평면 및 가림 오브젝트 Occlusion Fade 규칙
globs: **/Assets/Scripts/Core/**/*.cs, **/Assets/Scripts/Player/**/*.cs, **/Assets/Scripts/Vision/**/*.cs, **/Assets/Scripts/UI/**/*.cs, **/Assets/Scripts/Editor/**/*.cs, **/Assets/Shaders/**/*, **/Assets/Materials/**/*
---

# ArcherCraftor 고정 아이소메트릭 시점 & 가림 컷아웃 규칙

## 1. 고정 아이소메트릭 시점 (Fixed Isometric Camera)
- **정투영(Orthographic) 고정 카메라**:
  - 카메라는 `Orthographic` 투영과 고정 아이소메트릭 각도(권장 `Pitch 30°~35.264°`, `Yaw 45°`, `Roll 0°`)를 유지합니다.
- **마우스 자유 카메라 회전(Orbit / Drag Rotation) 금지**:
  - ArcherCraftor는 마우스 이동(360° 조준), 좌클릭(기본 화살), 우클릭(특수 화살), 마우스 휠(탄종 전환)이 이미 모든 마우스 입력을 점유하는 듀얼 클릭 궁술 액션 슈터입니다.
  - 차징 조준 안정성과 `WASD` 이동 방향 인지 일관성을 지키기 위해 런타임 마우스 드래그/자유 카메라 회전 기능을 구현하지 않습니다.

## 2. Aim Peek (조준 방향 시야 확장 유지)
- 기존 Aim Peek 동작은 고정 아이소메트릭 시점에서도 동일하게 유지합니다.
- 마우스 커서가 향한 방향을 기준으로 카메라가 월드 평면에서 일정 비율(`aimPeekMultiplier`)만큼 부드럽게(`SmoothDamp`) 선행 이동하며, 최대 오프셋(`maxPeekDistance`)을 넘지 않도록 클램핑합니다.
- Aim Peek는 카메라 회전을 변경하지 않고 위치 오프셋만 적용하여 조준선과 탄도 가독성을 해치지 않습니다.

## 3. 가슴 높이 조준 평면 & 시차(Parallax) 방지 규격
- **가슴 높이 Aim Plane 통일**:
  - 아이소메트릭 사선 시점에서 바닥 평면(`Y = 0`)으로 마우스 레이캐스트를 수행하면 적 몸통을 겨냥해도 화살이 적 뒤쪽 바닥으로 빗나가는 시차 오류가 발생합니다.
  - 따라서 마우스 조준 평면(`Aim Plane`)과 화살 발사/비행 높이는 바닥이 아닌 **가슴 높이(`aimPlaneHeight`, 기본 권장 `0.8m`)**로 통일합니다.
- **발바닥 중앙 피벗 & 발밑 그림자**:
  - 2D 빌보드 캐릭터·적·배경 프랍 스프라이트는 피벗을 **발바닥 중앙(Bottom-Center)**에 고정하고, 발밑에 선명한 **바닥 그림자(Blob Shadow)**를 배치해 실제 월드 위치와 히트박스 기준점을 직관적으로 인지시킵니다.
- **전 아트 리소스 2D 통일 원칙**:
  - 캐릭터·적뿐만 아니라 건물·나무·기둥 등 모든 배경/환경 아트 리소스도 2D 스프라이트로 제작합니다.
  - 3D 오브젝트/콜라이더는 월드 XZ 공간 배치, 이동/투사체 물리 충돌, `OcclusionFadeController` 시선 가림 판정 볼륨 및 초기 그레이박싱 용도로만 제한합니다.
- **조준 가이드 투영 일치**:
  - 조준 부채꼴(`AimConeGuide`, $120^\circ \to 0^\circ$) 및 사거리 링은 월드 이동 평면(XZ) 투영과 동일한 평면/비율로 렌더링합니다.

## 4. 가림 오브젝트 반투명 컷아웃 (Occlusion Fade)
- **선별적 가림 해소**:
  - 카메라에서 플레이어(및 필요 시 조준선/교전 대상 주변)로 향하는 시선(Line-of-Sight)을 가로막는 건물·나무·기둥·지붕(`Obstacle` / `Occluder` 레이어)만 선택적으로 반투명 또는 디더 컷아웃(Dither / Alpha Cutout) 처리합니다.
- **Zero-GC NonAlloc 강제**:
  - `Update()` / `FixedUpdate()` / `LateUpdate()`에서 `Physics.RaycastAll`, `Physics.SphereCastAll`, `Physics.OverlapSphere` 등 힙 할당 API 호출을 금지합니다.
  - 반드시 사전 할당 고정 버퍼를 사용하는 `Physics.RaycastNonAlloc` / `Physics.SphereCastNonAlloc` 등 `NonAlloc` API만 사용합니다.
- **머티리얼 인스턴스 누수 금지 (`MaterialPropertyBlock`)**:
  - 런타임에 가림 오브젝트 투명도/컷아웃 반경을 제어할 때 `renderer.material` 반복 접근을 금지하며, 반드시 **`MaterialPropertyBlock`**(예: `_OcclusionFade`, `_PlayerScreenPos`) 또는 공유 머티리얼 프로퍼티를 사용합니다.
- **시인성 & 보간 규격**:
  - 2D 프랍 가림 페이드는 디더링 점 깨짐 대신 부드러운 알파 블렌딩(`Transparent` + `SortingGroup` 발바닥 깊이 정렬)을 사용하며, 페이드 최소 알파는 **`0.20 ~ 0.70` (권장 `0.50`)** 범위를 유지해 가림 구조물의 형태와 질감을 잃지 않으면서 플레이어·적·독기 탄막이 선명히 보이도록 합니다.
  - 플레이어가 프랍 뒤쪽에서 가려질 때만 페이드하고, `MoveTowards` / `SmoothDamp` 기반 부드러운 페이드 전환을 적용합니다.
