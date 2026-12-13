# 0.10.8.0 · 어종 아이템 툴팁 수집 체크

게시: 2026-12-13T14:23:50Z / 2026-12-13 23:23:50 KST. 사용자가 `cf3d60c` 개발본의 원본 체크 모습을 대표 확인하고 배포를 요청했다. 추가 고정 Release 실기는 명시적 지시로 생략했으며 Release/설치 원본/공용 동기화·실제 공유 raw22필드 확인을 완료했다. 실제 클라이언트 업데이트는 확인 대기다.

| 항목 | 값 |
|---|---|
| [공개 Release](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/v0.10.8.0) | ID480491436 · draft=false/prerelease=false |
| 빌드·태그 소스 | 1b96f332d6e312ce435ee8ee74e41f3d144fab97 |
| [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49117336492) | 같은 소스 SHA · success |
| 설치 원본 커밋 | bfa9f338270d8b5b168666e760ee18425131b9e0 · repo/release.json |
| [공용 동기화](https://github.com/PlatyDuckbill/DuckbillRepo/actions/runs/49121269476) | success · 공용 커밋2cd732da257a41c213fa879f9a79ceb44950241c |

## 변경과 확인 범위

- 수집한 어종을 게임 기본 아이템 툴팁의 체크로 확인한다. 설치 클라이언트의 기본 수집 체크 이미지/배치를 사용하고 기존 도감·저장·수동 수집 판정을 공유한다. [구현·대표 확인·잔여](../collection/COLLECTION.md#게임-원본-체크-이미지와-배치-사용-같은-날).
- [영어 공개 안내](../../releases/0.10.8.0.md)와 내장 한영 안내/설치 Changelog를 한 기능·한 문장으로 맞췄다. 내장 요청 시각은2026-12-13T13:43:38Z이며 실제 GitHub 게시 시각과 구분한다.
- 이전0.10.7.2의 실제 어획 배너 복구 확인과 기존 버전의 개별 실기 대기는 유지한다. 체크의 중복·미수집/Unknown·호버 전환/닫힘·게임 UI 배율/재로드·글로벌은 개별 대기다.

## 패키지와 게시

- 버전/API: 0.10.8.0/API15. SDK·의존성·설정 schema30/기록 schema2는 유지한다.
- KR/글로벌/최소 지원15.0.3.6 locked restore·Release 경고0/오류0. 한영1,283키/형식 인자·컴파일 전체 문자열, 내장 자료/고지7개, 내장22개 안내/새1항목·설치 Changelog·영어 노트 일치를 확인했다.
- `prepare-release.ps1`로 고정한 ZIP은 `artifacts/share/0.10.8.0/DuckbillFisher-0.10.8.0.zip`(824697바이트/7파일)이다. SHA256은 `daa69a6ad0d95b03e4ba423b6cb2b934b55718c6968e66e4796e65c941e2197b`이며 추출 DLL은 `DUCKBILL_ROOT/.cache/release-validation/0.10.8.0/DuckbillFisher.dll`이다. DLL SHA256은 `28bb00bd6e959fd95bb9c1c5b991187b5ff9093e2f78869f10ecb3180e16cb9f`이며 추출7파일을 빌드 출력과 대조했다. 검증 도구/보고서는 `.cache/release-0.10.8.0/validate.ps1`·`.cache/release-build/0.10.8.0-validation.json`이다.
- 고정 Release 실기: 추출 DLL 경로/확인 항목을 안내한 뒤 사용자가 “추가 실기는 생략하고 게시 진행”을 명시했다. `InGameVerified=false/SkipInGameApproved=true`로 위 고정 ZIP을 게시하며 개발본 대표 확인을 ZIP 실기로 대체하지 않는다.
- 소스 push와 정확한 SHA의 Plogon 성공 뒤 새 태그/Release를 공개했다. 서버 자산 digest/크기·익명 ZIP/체크섬/태그 아이콘 HTTP200과 원본 해시를 확인했다. 영수증은 `.cache/release-0.10.8.0/published-DuckbillFisher.json`이며 `PublicAssetsVerified=true`다.
- 익명 자산 확인 뒤 설치 JSON을 커밋/푸시했다. 설치 원본 커밋의 추가 [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49121252843)도 success다. 공용 동기화 성공 뒤 고정 커밋과 실제 공유 `https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json`의0.10.8.0/Fisher22필드를 후보와 완전 대조했다. 처음에는 실제 URL이0.10.7.2 캐시를 반환했으며2026-12-13T14:31:16Z의 일반 요청에서 새 버전을 확인했다. 캐시 우회 URL을 완료 근거로 쓰지 않았다.
- 공용4개 항목을 보존하고 각 프로젝트의 잠긴 원본 manifest/해시와 전체 필드를 확인했다. 작업 중 DuckbillDock이 별도 원본 커밋842faf9ff910ddf77140b1c00f43071dad04b024에서0.1.0.1→0.1.0.2로 갱신됐으며 이를 이전 값으로 덮어쓰지 않았다. Tweak0.5.1.0/Calendar0.6.0.1도 잠긴 원본과 일치한다. 근거는 `.cache/release-0.10.8.0/shared-verification.json`이며 `ActualSharedUrlVerified=true/CurrentLockedSourcesMatched=true`다.
- 테스트는 요청이 없어 추가/실행하지 않는다.
