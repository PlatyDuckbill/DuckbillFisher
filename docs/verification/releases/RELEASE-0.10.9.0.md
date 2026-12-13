# 0.10.9.0 · 어획 배너 표시 시간과 파란 터주왕 보강

상태: 배포 준비 중. 사용자가 배너 표시 시간 조절과 파란 테마 터주왕 연출 보강(`ddfc748`)의 배포를 요청해 추가 고정 Release 실기는 생략하고 게시 절차를 진행한다. `InGameVerified=false/SkipInGameApproved=true`다.

## 변경과 확인 범위

- 어획 배너 표시 시간을 4~20초(기본 10초)로 조절·초기화할 수 있고, 낚시의 순간 테마의 터주왕 연출을 물보라·파동·반짝임 중심으로 보강했다. [개발본 기록·확인 순서](../alerts/SPAWN-ALERTS.md#배너-표시-시간과-파란-터주왕-보강-개발본-2026-12-14).
- [영어 공개 안내](../../releases/0.10.9.0.md)와 내장 한영 안내/설치 Changelog를 한 기능·한 문장으로 맞췄다. 내장 요청 시각은 2026-12-13T16:03:00Z이며 실제 GitHub 게시 시각과 구분한다.
- 표시 시간·새 연출·저장/복원(schema31)·실제 어획 적용과 이전 0.10.7.2 어획 배너 복구·0.10.8.0 툴팁 체크 개별 대기는 유지한다.

## 패키지와 게시

- 버전/API: 0.10.9.0/API15. SDK·의존성·기록 schema2는 유지하고 설정 schema31·백업 형식1을 사용한다.
- KR/글로벌/최소 지원 15.0.3.6 locked restore·Release 경고0/오류0. 한영 1,289키/형식 인자·컴파일 전체 문자열, 내장 자료/고지 7개, 내장 23개 안내/새 2항목·설치 Changelog·영어 노트 일치를 확인했다.
- `prepare-release.ps1`로 고정한 ZIP은 `artifacts/share/0.10.9.0/DuckbillFisher-0.10.9.0.zip`(826699바이트/7파일)이다. SHA256은 `f8ddb56fd3b8d1478f9e75fb07ac531c8b77a48cc9c66d1d28c219a4edcf8311`이며 추출 DLL은 `DUCKBILL_ROOT/.cache/release-validation/0.10.9.0/DuckbillFisher.dll`이다. DLL SHA256은 `faa610688fb64bb70ff7110a4ebfefa180c51369a3f123e1f42bb0b2d79bed05`이며 추출 7파일을 빌드 출력과 대조했다. 검증 도구/보고서는 `.cache/release-0.10.9.0/validate.ps1`·`.cache/release-build/0.10.9.0-validation.json`이다.
- 소스 push/Plogon·태그/Release·익명 자산 해시·설치 JSON/공용 실제 raw URL: 준비 중.
- 테스트는 요청이 없어 추가/실행하지 않는다.
