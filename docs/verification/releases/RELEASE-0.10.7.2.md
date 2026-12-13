# 0.10.7.2 · 어획 배너 KR 수신 보완

게시: 2026-12-13T09:32:09Z / 2026-12-13 18:32:09 KST. 친구와 같은 배포판에서 시험하도록 사용자가 배포를 요청해 추가 고정 Release 실기는 배포 후 수행한다. InGameVerified=false/SkipInGameApproved=true다. Release/설치 원본/공용 동기화와 실제 공유 raw URL의0.10.7.2 반영·22필드 일치를 확인했다.

| 항목 | 값 |
|---|---|
| 버전 | 0.10.7.2 · API15 · 설정 schema30/낚시 기록 schema2 |
| [공개 Release](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/v0.10.7.2) | ID480261311 · draft=false/prerelease=false |
| 빌드·태그 소스 | 922915d9fdde541bd09fa944cd45a4f269b81974 |
| 고정 후보 | artifacts/share/0.10.7.2 |
| ZIP | DuckbillFisher-0.10.7.2.zip · 814894바이트/7파일 |
| ZIP SHA256 | 8302b4e17cc493512f064aa28eb044f7de685345a99087b1bf5013e8b3ecf79e |
| Plugin DLL SHA256 | d92e1c47d76c52e79b1b753ca4749a0e8c8b27afb52998e6c8d1f698da88987a |
| 고정 DLL | DUCKBILL_ROOT/.cache/release-validation/0.10.7.2/DuckbillFisher.dll |
| [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49092967691) | 배포 소스와 같은 SHA · success |
| 설치 원본 커밋 | 8b4577cce8ef7bd661c7e7564cfbfc9da23e04d0 · repo/release.json |
| [공용 동기화](https://github.com/PlatyDuckbill/DuckbillRepo/actions/runs/49093229588) | success · f920ac3c90e3bbe91d4a575c409b4f47f67e04d6 |

## 범위와 원인 재점검

- KR 정상 월드가 IsPublic=false라서 어획 로그를 버리던 조건을 제거했다. 월드 ID/이름·본인 또는 현재 주변 플레이어와의 정확한 이름+홈월드와 기존 로그/수명/표시 범위는 유지한다. [원인·확인 순서](../alerts/SPAWN-ALERTS.md#kr-실제-어획-배너-누락-보완-2026-12-13).
- 0.10.7.1 실제 배포 DLL의 IL에서 Initialize의 World.get_IsPublic 뒤 false 분기가 worlds.Add를 건너뛰고, OnLog가 홈월드 미포함이면 큐잉 전에 반환함을 재확인했다. KR/글로벌 현재 시트를 다시 읽어 KR5개 서버2075/2076/2077/2078/2080이 모두 false이고, 붉은꼬리 좀비는 일반 Item24206/FishParameter661/내장 Big임도 확인했다. 전체 선택은 이 수신 차단보다 뒤에 있어 우회하지 못한다.
- 고정0.10.7.2 ZIP에서 추출한 DLL도 IL을 대조해 IsPublic 호출1→0과 이름 있는 World 검사·플레이어 source/홈월드 멤버십 검사가 유지됨을 확인했다. 근거: .cache/release-0.10.7.2/world-filter-recheck.json, .cache/trophy-runtime-audit/Program.cs·observed-worlds.json. 이 차단 결함은 데이터/실제 배포 바이너리에서 확인했지만 수정 후 실제 어획 복구는 아직 확인하지 않았다.
- 사용자 지시로 내장 한영 안내·설치 Changelog·GitHub 노트 본문5개 항목은0.10.7.1과 동일하다. 버전만0.10.7.2로 올리고 수정 안내나 중복 내장 항목을 추가하지 않았다. [영어 안내](../../releases/0.10.7.2.md). 내장 요청 시각2026-12-13T09:28:45Z는 GitHub 실제 게시 시각과 구분한다.

## 검증과 게시

- KR/글로벌/최소 지원15.0.3.6 locked restore·Release 경고0/오류0. prepare-release.ps1로 ZIP을 고정하고 추출7파일/빌드 해시·버전/API·한영1,282키/컴파일 전체 값·내장 자료/고지7개·내장21개 통합 안내와 노트5항목 일치를 확인했다. 기존 설치 Changelog와 영어 노트 본문의 완전 일치도 확인했다. 테스트는 추가/실행하지 않았다.
- 정확한 소스의 Plogon 성공 뒤 새 태그/Release를 공개했다. 자산 digest/크기·익명 ZIP/체크섬/태그 아이콘 HTTP200/원본 해시를 확인한 뒤 설치 JSON을 커밋·푸시하고 공용 동기화를 실행했다. 영수증/검증 도구는 .cache/release-0.10.7.2/published-DuckbillFisher.json·validate.ps1, 보고서는 .cache/release-build/0.10.7.2-validation.json이다.
- 공용 고정 커밋의 Fisher22필드·잠긴 원본 manifest/해시와 다른 플러그인 보존을 대조했다. 처음에는 우회 인자 없는 실제 공유 main/pluginmaster.json이 이전0.10.7.1 캐시를 반환했다. 이후 같은 URL의 일반 요청으로0.10.7.2/Fisher22필드·잠긴 원본 전체 필드 일치를 확인했다. Tweak0.5.1.0/Calendar0.6.0.0/Dock0.1.0.1과4개 항목을 보존했으며 근거는 .cache/release-0.10.7.2/shared-verification.json이다. 이는 저장소 반영 확인이고 실제 클라이언트 업데이트/어획 확인은 대기다.

## 확인 대기

두 사용자가0.10.7.2로 업데이트해 기능ON/전체로 같은 위치에서 터주를 수동 어획하고, 잡은 사람 본인/주변 상대에게 한 번씩 배너가 나타나는지 확인한다. 이후 파티원 겸 친구의 관계 조합·한영/크기/새 디자인·System 음량·저장/재로드와 이전 버전 잔여를 별도 대조한다. 이번 게시로 실제 수신 정상이나 기존0.10.7.1 실패 보고를 완료 처리하지 않는다.
