---
name: build-release
description: >-
  Guides pre-release 5-gate verification, Unity EditMode/PlayMode test runs,
  hybrid asset sync checks, Windows/Steam build checklists, SteamPipe staging,
  and changelog generation for ArcherCraftor. Use this skill when preparing a
  demo, playtest, Steam Next Fest build, or release candidate.
---

# Build, Verification & Steam Release Workflow (`build-release`)

ArcherCraftor의 PC(Steam / Standalone Windows, Unity `6000.3.22f1`) 빌드를 검증하고 안전하게 배포하기 위한 표준 런북입니다.

## Step 1: 릴리스 대상 및 범위 확정
1. 배포 채널 확인: `Internal QA` / `Steam Playtest` / `Steam Demo (Next Fest)` / `Full Release`.
2. [`docs/TASKS.md`](../../../../../docs/TASKS.md)와 최근 `git log`를 대조해 이번 빌드에 실제 포함되는 기능과 알려진 제한사항을 확정합니다.

## Step 2: 5단계 릴리스 게이트 실행 (순차 실행, 실패 시 즉시 중단)

### Gate 1 — 프로젝트 하네스 정합성
```powershell
powershell -ExecutionPolicy Bypass -File scripts/harness/verify.ps1
```
- 종료 코드 `0` (`[PASS] All harness verification gates passed successfully!`) 필수.
- 6단계 게이트(메타, 어셈블리, C# 가드레일, 테스트 구조, 하이브리드 에셋, `.githooks` `core.hooksPath` 및 한국어 커밋 메시지 검증)를 포함합니다. 미활성화 시 `powershell -ExecutionPolicy Bypass -File scripts/harness/install-git-hooks.ps1`를 먼저 실행합니다.

### Gate 2 — Unity 자동화 테스트
```powershell
powershell -ExecutionPolicy Bypass -File scripts/harness/run-tests.ps1
```
- Unity 에디터 연동 환경에서 EditMode/PlayMode 전수 통과 확인. (Unity CLI 미가용 환경이면 미실행 사유를 명확히 기록하고 CI/로컬 에디터 수동 실행 항목으로 에스컬레이션)

### Gate 3 — 하이브리드 에셋 동기화 상태 확인
```powershell
powershell -ExecutionPolicy Bypass -File scripts/sync-assets.ps1 -Status
git lfs status
```
- Git LFS 바이너리가 포인터 상태로 남아있지 않은지, Google Drive 대용량 원본(`Assets/ExternalAssets/` 등)이 누락되지 않았는지 확인합니다.

### Gate 4 — 빌드 설정 & 스모크 체크리스트
- [ ] `ProjectSettings/ProjectSettings.asset` 버전(SemVer) 및 제품명 확인
- [ ] `EditorBuildSettings.asset`에 릴리스용 씬만 올바른 순서로 등록되었는지 확인(임시 테스트 씬 혼입 여부)
- [ ] 타겟 플랫폼: `StandaloneWindows64`, Scripting Backend 및 URP 품질 프리셋 확인
- [ ] 빌드 산출물(`Builds/`)이 `.gitignore`에 의해 Git 추적에서 제외되는지 확인
- [ ] 인게임 스모크 테스트 항목: 실행 → WASD 이동 → 360° 조준 → 좌클릭 속사/차징 → 마우스 휠 탄종 전환 → 우클릭 특수 화살 → Space 대시 → FOV 정상 렌더링

### Gate 5 — 시크릿 & 보안 누출 차단
```powershell
git status -s
```
- `.env`, `*.keystore`, `*.jks`, `*.publishsettings`, `.asset-sync.local.json`, Steam 계정 비밀번호/Guard 토큰/실제 `app_build_*.vdf` 자격 증명이 커밋 대상에 포함되지 않았는지 반드시 확인합니다.

## Step 3: SteamPipe 스테이징 & 체인지로그 작성
1. SteamPipe 배포 시 VDF 파일(`app_build.vdf`, `depot_build.vdf`)의 `ContentRoot`, `AppID`, `DepotID`, `Desc`는 환경변수/로컬 시크릿과 분리된 템플릿으로 관리합니다.
2. 유저 대면 릴리스 노트(`CHANGELOG.md` 또는 패치노트 초안)를 `Added / Changed / Fixed / Known Issues` 형식으로 작성합니다.

## Step 4: Go / No-Go 리포트 및 마케팅 인계
1. 5개 게이트의 **실제 실행 결과**를 표(Gate / Command / Status / Notes)로 보고합니다.
2. 배포 가능(`GO`) 판정 시 버전, 빌드 번호, 확정 패치노트를 [`.agent/handoff-protocol.md`](../../../../handoff-protocol.md) 양식으로 `marketing-strategist`에 인계합니다.
