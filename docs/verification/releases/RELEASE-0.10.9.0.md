# 0.10.9.0 · 어획 배너 표시 시간과 파란 터주왕 보강

게시: 2026-12-13T16:06:16Z / 2026-12-14 01:06:16 KST. 사용자가 배너 표시 시간 조절과 파란 테마 터주왕 연출 보강(`ddfc748`)의 배포를 요청해 추가 고정 Release 실기는 생략하고 게시 절차를 완료했다. Release/설치 원본/공용 동기화·실제 공유 raw22필드 확인을 완료했으며 실제 클라이언트 업데이트/동작 확인은 대기다.

| 항목 | 값 |
|---|---|
| [공개 Release](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/v0.10.9.0) | ID480573752 · draft=false/prerelease=false |
| 빌드·태그 소스 | ebfc03e02eb061a9e216e45982ced28c81c5615b |
| [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49131685569) | 같은 소스 SHA · success |
| 설치 원본 커밋 | 76968ebb9b96cf96a6d96d9ebfd1adaf72c87352 · repo/release.json |
| [공용 동기화](https://github.com/PlatyDuckbill/DuckbillRepo/actions/runs/49131999817) | success · 공용 커밋251a66a8fc2b6f6aeb5909adffd6de2ee7f81911 |

## 변경과 확인 범위

- 어획 배너 표시 시간을 4~20초(기본 10초)로 조절·초기화할 수 있고, 낚시의 순간 테마의 터주왕 연출을 물보라·파동·반짝임 중심으로 보강했다. [개발본 기록·확인 순서](../alerts/SPAWN-ALERTS.md#배너-표시-시간과-파란-터주왕-보강-개발본-2026-12-14).
- [영어 공개 안내](../../releases/0.10.9.0.md)와 내장 한영 안내/설치 Changelog를 한 기능·한 문장으로 맞췄다. 내장 요청 시각은 2026-12-13T16:03:00Z이며 실제 GitHub 게시 시각과 구분한다.
- 표시 시간·새 연출·저장/복원(schema31)·실제 어획 적용과 이전 0.10.7.2 어획 배너 복구·0.10.8.0 툴팁 체크 개별 대기는 유지한다.

## 패키지와 게시

- 버전/API: 0.10.9.0/API15. SDK·의존성·기록 schema2는 유지하고 설정 schema31·백업 형식1을 사용한다.
- KR/글로벌/최소 지원 15.0.3.6 locked restore·Release 경고0/오류0. 한영 1,289키/형식 인자·컴파일 전체 문자열, 내장 자료/고지 7개, 내장 23개 안내/새 2항목·설치 Changelog·영어 노트 일치를 확인했다.
- `prepare-release.ps1`로 고정한 ZIP은 `artifacts/share/0.10.9.0/DuckbillFisher-0.10.9.0.zip`(826699바이트/7파일)이다. SHA256은 `f8ddb56fd3b8d1478f9e75fb07ac531c8b77a48cc9c66d1d28c219a4edcf8311`이며 추출 DLL은 `DUCKBILL_ROOT/.cache/release-validation/0.10.9.0/DuckbillFisher.dll`이다. DLL SHA256은 `faa610688fb64bb70ff7110a4ebfefa180c51369a3f123e1f42bb0b2d79bed05`이며 추출 7파일을 빌드 출력과 대조했다. 검증 도구/보고서는 `.cache/release-0.10.9.0/validate.ps1`·`.cache/release-build/0.10.9.0-validation.json`이다.
- 고정 Release 실기: 사용자가 배포 진행을 직접 요청해 `InGameVerified=false/SkipInGameApproved=true`로 위 고정 ZIP을 게시했다.
- 소스 push와 정확한 SHA의 Plogon 성공 뒤 새 태그/Release를 공개했다. 서버 자산 digest/크기·익명 ZIP/체크섬/태그 아이콘 HTTP200과 원본 해시를 확인했다. 영수증은 `.cache/release-0.10.9.0/published-DuckbillFisher.json`이며 `PublicAssetsVerified=true`다.
- 익명 자산 확인 뒤 설치 JSON을 커밋/푸시했다. 설치 원본 커밋의 추가 [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49131977019)도 success다. 공용 동기화 성공 뒤 고정 커밋과 실제 공유 `https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json`의 0.10.9.0/Fisher22필드를 후보와 완전 대조했다. 처음에는 실제 URL이 0.10.8.0 캐시를 반환했으며 2026-12-13T16:11:25Z의 일반 요청에서 새 버전을 확인했다. 캐시 우회 URL을 완료 근거로 쓰지 않았다.
- 공용 4개 항목을 보존하고 각 프로젝트의 잠긴 원본 manifest/해시와 전체 필드를 확인했다. Tweak 0.5.2.0·Calendar 0.6.0.1·Dock 0.1.0.2 모두 변경 없이 잠긴 원본과 일치한다. 근거는 `.cache/release-0.10.9.0/shared-verification.json`이며 `ActualSharedUrlVerified=true/CurrentLockedSourcesMatched=true`다.
- 테스트는 요청이 없어 추가/실행하지 않는다.
