---
name: sound-design
description: >-
  Guides bow charging/release SFX, 5-special-arrow tap/charge sound layering,
  Field Quick-Crafting & UI audio cues, 5-climate BGM/ambience, Unity
  AudioMixer bus architecture, AudioSource pooling, voice limiting, and Git
  LFS/Drive audio asset pipelines for ArcherCraftor. Use this skill when
  designing, importing, mixing, or wiring SFX, BGM, ambience, or audio
  managers under Assets/Audio and Assets/Scripts/Audio.
---

# Sound Design, Mixing & Audio Pipeline Workflow (`sound-design`)

ArcherCraftor의 궁술 타격감, 현장 즉석 제작 피드백, 5기후 사운드스케이프 및 Unity `AudioMixer`/풀링 시스템을 일관된 성능과 음향 품질로 구현·검증하는 표준 런북입니다.

## Step 1: 기획·전투·VFX 컨텍스트 로드
작업 전 아래 기준 문서를 확인하여 조작 체계·기믹·시각 연출과 음향 타이밍이 어긋나지 않도록 합니다.
1. [`docs/GameConcept.md`](../../../../../docs/GameConcept.md) — 120°→0° 차징 조준, 듀얼 퀴버, 5종 특수 화살 속사/차징 기믹
2. [`docs/Story.md`](../../../../../docs/Story.md) — 5기후 지역(숲/화산/설원/폭풍/늪지)과 오염 vs 정화 테마
3. [`docs/ItemSystem.md`](../../../../../docs/ItemSystem.md) — 장비 슬롯(스카프 등 UI 전용 장비는 UI 장착음만 사용)
4. [`docs/TASKS.md`](../../../../../docs/TASKS.md) — 현재 오디오 관련 구현 백로그
5. [`rules/audio-standards.md`](../../rules/audio-standards.md) 및 [`skills/vfx-effects/SKILL.md`](../vfx-effects/SKILL.md) — 버스·풀링·네이밍 규약 및 VFX 동기화 기준

## Step 2: 사운드 큐 명세표 (Audio Cue Sheet) 설계
신규 사운드를 추가하거나 개편할 때 아래 항목을 먼저 정의합니다.
1. **트리거 & 이벤트 매핑**: 어떤 C# 이벤트(`OnChargeUpdated`, `OnFired`, `OnArrowSwitched`, `OnCrafted`, `OnDied` 등) 또는 상태 전이에 연결되는지 명시.
2. **속사(Tap) vs 차징(Hold) 음향 분리**:
   - 기본 화살/5종 특수 화살 모두 속사의 짧은 어택감과 완충($C \ge 0.85$)의 묵직한 저역·여운을 분리 설계.
   - 완충 락온 신호, 현장 즉석 제작(0발 자동 조합 및 `Q`/`E` 일괄 조합), 탄종 전환(휠 스크롤)의 즉각적인 청각 구분 확보.
3. **믹서 & 다이내믹 파라미터**:
   - 목표 버스(`BGM`, `Ambience`, `SFX_Player`, `SFX_Enemy`, `SFX_UI`).
   - 피치 변조 범위(예: `0.94~1.06`), 볼륨, 동일 큐 최소 재트리거 쿨다운(`0.04~0.08s`), 최대 동시 발음 상한.
   - 적 탄막 경고음과 플레이어 피격음의 우선순위(필요 시 BGM/Ambience 덕킹).

## Step 3: AudioMixer, Zero-GC 풀링 & 임포트 구현 체크리스트
- [ ] `Master` → `BGM`, `Ambience`, `SFX_Player`, `SFX_Enemy`, `SFX_UI` 5-Bus 구조 준수
- [ ] 사전 할당된 `AudioSource` 풀 사용 (`Update()` 내 동적 `AudioSource` 생성 및 `PlayClipAtPoint` 금지)
- [ ] 동일 SFX 쿨다운 및 최대 동시 발음 수 제한 적용 (다중 피격·탄막 중첩 클리핑 차단)
- [ ] `Update()` / `FixedUpdate()` 내 `new`, `LINQ`, `Find*` 금지 (`ArcherCraftor.Audio` 네임스페이스 준수)
- [ ] Unity 임포트 `LoadType`: 짧은 SFX(`≤ 2s`) = `Decompress On Load`, BGM/긴 앰비언스(`> 10s`) = `.ogg`(Vorbis) + `Streaming`
- [ ] 라우드니스 기준: BGM `-16 ~ -14 LUFS`, SFX 피크 `-1 dBTP` 이하

## Step 4: 하이브리드 에셋 분기 & 하네스 검증 (필수)
1. **저장소 배치 검증**:
   - 인게임 실사용 오디오(`.wav`, `.ogg`, `.mp3`, `.flac`, `.m4a`, `.aif`, `.aiff`): `Assets/Audio/` 하위에 배치하고 **Git LFS** 추적 및 파일당 **20 MB 이하** 유지.
   - DAW 프로젝트(`.als`, `.flp`, `.cpr`, `.rpp`), 대용량 스템/아카이브(`.zip`, `.7z`), 외부 사운드 팩(`Assets/ExternalAssets/`): **Google Drive**(`scripts/sync-assets.ps1`)로 관리하며 Git 커밋 금지.
2. **하네스 통합 검증 실행**:
   ```powershell
   powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1
   ```
   - Gate 1(`.meta` 1:1 일치), Gate 3(`ArcherCraftor.Audio` C# 가드레일), Gate 5(Git LFS 추적 및 용량 제한) 모두 `[PASS]`를 확인합니다.

## Step 5: 인수인계
- 신규 오디오 큐 ID, 믹서 파라미터명, 구독할 이벤트 시그니처(`Action<ArrowType>` 등) 또는 트레일러 사운드 큐 포인트를 [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `unity-coder`, `vfx-tech-artist`, `marketing-strategist`에 전달합니다.
