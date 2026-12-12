---
trigger: glob
description: ArcherCraftor Unity 오디오·SFX·BGM·AudioMixer 및 AudioSource 풀링 규칙
globs: **/Assets/Audio/**/*, **/Assets/Scripts/Audio/**/*.cs
---

# ArcherCraftor 오디오 및 사운드 디자인 표준 규칙

## 1. 폴더 구조, 네임스페이스 및 네이밍
- **에셋 디렉토리**: `Assets/Audio/SFX/`, `Assets/Audio/BGM/`, `Assets/Audio/Ambience/`, `Assets/Audio/Mixers/`
- **코드 디렉토리 및 네임스페이스**: `Assets/Scripts/Audio/**/*.cs`는 반드시 `ArcherCraftor.Audio` 네임스페이스를 사용합니다.
- **오디오 파일 네이밍**:
  - 효과음: `SFX_<Category>_<Action>_<Variant>` (예: `SFX_Bow_QuickRelease_01`, `SFX_Arrow_Blast_ChargeImpact_01`, `SFX_Craft_QuickCombine_01`)
  - 배경음: `BGM_<Region>_<State>` (예: `BGM_Forest_Explore`, `BGM_Forest_Purified`)
  - 환경음: `AMB_<Region>` (예: `AMB_Volcano_Canyon`)

## 2. AudioMixer 5-Bus 계층
모든 런타임 오디오 출력은 아래 `AudioMixerGroup` 중 하나로 라우팅해야 합니다:
- `Master`
  - `BGM` (지역 배경음, 보스 테마)
  - `Ambience` (5기후 환경 루프)
  - `SFX_Player` (활 차징/발사, 대시, 5종 특수 화살, 즉석 제작)
  - `SFX_Enemy` (적 탄막 발사, 피격, 정화/사망, 경고음)
  - `SFX_UI` (탄종 전환, 장비창/HUD 클릭, 경고 알림)

## 3. Zero-GC 풀링, 보이스 제한 및 이벤트 디커플링
- **오브젝트 풀링 필수**: 사전 할당된 `AudioSource` 풀만 사용하며, `Update()` / `FixedUpdate()` 내 `AudioSource` 동적 생성이나 `AudioSource.PlayClipAtPoint` 사용을 금지합니다.
- **동시 발음 제한 & 쿨다운**: 동일 SFX 큐에는 최소 재트리거 쿨다운(`0.04~0.08초`)과 최대 동시 발음 상한을 적용하고, 반복 사운드는 피치(`0.94~1.06`)·볼륨을 미세 변조합니다.
- **이벤트 구독 결합**: 전투·제작·UI 로직이 오디오 구현에 직접 의존하지 않도록 `System.Action` 이벤트를 구독해 재생합니다.

## 4. Unity 임포트 및 Git LFS / Google Drive 경계
- **임포트 설정**: 짧은 SFX(`≤ 2s`)는 `Decompress On Load`, BGM·긴 앰비언스(`> 10s`)는 `.ogg`(Vorbis) + `Streaming`을 권장합니다.
- **라우드니스 기준**: BGM `-16 ~ -14 LUFS`, SFX 피크 `-1 dBTP` 이하로 클리핑을 방지합니다.
- **Git LFS vs Google Drive**: 인게임 오디오(`.wav`, `.ogg`, `.mp3`, `.flac`, `.m4a`, `.aif`, `.aiff`)는 파일당 **20 MB 이하**로 유지하여 Git LFS(`.gitattributes`)로 관리하고 짝꿍 `.meta`를 유지합니다. DAW 원본 프로젝트와 `Assets/ExternalAssets/` 사운드 팩은 Google Drive(`scripts/sync-assets.ps1`)로 관리합니다.
