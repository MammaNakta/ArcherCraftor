---
trigger: glob
description: ArcherCraftor 전투 수식 및 차징 조준 메커니즘 명세
globs: **/Assets/Scripts/Combat/**/*.cs, **/Assets/Scripts/Player/**/*.cs
---

# ArcherCraftor 전투 메커니즘 규칙 명세

## 1. 조준 시스템 수식 (Aiming & Charging)

활시위를 당길수록(차징 비율 $C \in [0.0, 1.0]$) 조준 각도는 좁아지고, 사거리는 증가합니다.

- **조준 부채꼴 각도**:
  $$\text{SpreadAngle}(C) = \text{Lerp}(120^\circ, 0^\circ, C)$$
  - 속사(Tap, $C = 0$): $120^\circ$ (넓은 근접 견제 범위)
  - 완충(Full Charge, $C = 1.0$): $0^\circ$ (완전한 일직선 정밀 저격)

- **조준 사거리**:
  $$\text{AimRange}(C) = \text{Lerp}(\text{MinRange}, \text{MaxRange}, C)$$

- **화살 비행 속도 & 대미지**:
  - $\text{Speed} = \text{Lerp}(\text{BaseSpeed} \times 0.7, \text{BaseSpeed} \times 1.5, C)$
  - $\text{Damage} = \text{Lerp}(\text{BaseDamage} \times 0.5, \text{BaseDamage} \times 2.2, C)$
  - 관통 횟수: $C \ge 0.85$ 일 때 추가 관통 횟수 $+2$

## 2. 아이소메트릭 조준 평면 & 시차 방지 (Isometric Aim Plane)

- 고정 아이소메트릭 시점에서는 마우스 조준 레이캐스트 평면(`Aim Plane`)과 화살 발사/비행 높이를 바닥(`Y = 0`)이 아니라 **가슴 높이(`aimPlaneHeight`, 권장 `0.8m`)**로 통일합니다.
- 적 몸통을 겨냥했을 때 시차로 인해 뒤쪽 바닥으로 빗나가는 현상을 방지하기 위해 발사 방향 계산과 조준 부채꼴(`AimConeGuide`) 투영 기준을 동일한 `Aim Plane`에 맞춥니다. (상세 카메라/가림 처리 규격은 `isometric-camera-occlusion.md` 참조)
