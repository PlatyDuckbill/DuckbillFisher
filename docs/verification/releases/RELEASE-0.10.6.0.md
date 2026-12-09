# 0.10.6.0 · 도감 동기화와 낚시 기록 개선

로컬 후보 준비: 2026-12-10 KST. 사용자가 업데이트 내역 정리와 배포를 요청했다. 고정 Release의 인게임 확인과 원격 게시는 대기다.

| 항목 | 값 |
|---|---|
| 후보 버전 | 0.10.6.0 · API15 · 설정 schema26/낚시 기록 schema2 유지 |
| 고정 후보 | `artifacts/share/0.10.6.0` |
| ZIP | `DuckbillFisher-0.10.6.0.zip` · 777,925바이트/7파일 |
| ZIP SHA256 | `d7c5e8dbb5bcb4548c3cfe692ca09fc61b361b6e95b784890cf6ddb1dc866ee3` |
| Plugin DLL SHA256 | `e71b313020fa4ab0acc50d9eb93044140b6be10c5f9da059049b2fea5a633098` |
| 고정 Release DLL | `DUCKBILL_ROOT/.cache/release-validation/0.10.6.0/DuckbillFisher.dll` |

## 변경과 검수

- [영어 릴리스 요약](../../releases/0.10.6.0.md)과 내장 한영 안내·설치 화면의6항목을 맞췄다. 도감 자동 동기화/완료 후 새로 연 도감 닫기, 이동 방지3모드, 루어·밑밥 기록, 한 줄 기록 표/간결한 툴팁, 물고기 더블클릭 아이템 링크, 현재 낚시터 미수집 터주 알림 설정 이동을 안내한다. 기존19개 내장 안내를 보존하며 요청 무렵의 내장 시각은2026-12-09T16:36:15Z다.
- KR·글로벌·최소 지원15.0.3.6의 locked restore와 Release 빌드 경고0/오류0. 최소 지원 참조 산출물을 prepare-release.ps1로 고정했다. 추출7파일/빌드 출력 해시·DLL/위성 리소스/manifest의0.10.6.0/API15·내장 자료/고지7개·한영 전체1,235키와 형식 인자가 일치한다. 데이터·의존성·저장 형식은 바꾸지 않았다. 테스트는 추가/실행하지 않았다.
- 검증 도우미 `.cache/release-0.10.6.0/validate.ps1`과 결과 `.cache/release-build/0.10.6.0-validation.json`을 사용했다. 고정 ZIP/추출 DLL을 다시 빌드해 교체하지 않는다. 도감 개발본 `d2e05c9` 사용자 “잘되는 중”은 대표 정상 보고이며 이 ZIP의 실기 확인을 대신하지 않는다.

## 게시와 확인 대기

- 배포 소스의 Plogon 성공·태그/Release 게시·익명 자산/태그 아이콘 해시·설치 JSON 게시·공용 실제 raw 일치 확인은 대기다.
- 고정 DLL로 `/dbfs` 첫/연속 도감 동기화와 새로 연 도감 닫기, 이동 방지3모드, 현재 루어 경과/재사용·다음 시전 분리, 타이머 최근 행·메인 한 줄 표/열 폭/스크롤, 목록 더블클릭 링크와 알림 체크 저장·한영/재로드를 확인한다. 각 기능의 개별 잔여는 [타이머](../fishing/TIMER-HISTORY.md)·[도감](../collection/GUIDE-SNAPSHOT.md)·[이동 계약](../native/GLOBAL-COMPAT.md)·[목록](../catalog/UI.md)·[알림](../alerts/SPAWN-ALERTS.md)에 유지한다.
