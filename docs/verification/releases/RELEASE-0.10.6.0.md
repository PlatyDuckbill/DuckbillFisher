# 0.10.6.0 · 도감 동기화와 낚시 기록 개선

게시: 2026-12-09T16:41:40Z / 2026-12-10 01:41:40 KST. 사용자가 업데이트 내역 정리와 배포를 요청하고 고정 Release에 대해 “추가 실기 생략하고 배포”를 선택했다. `InGameVerified=false`, `SkipInGameApproved=true`로 기록한다.

| 항목 | 값 |
|---|---|
| 후보 버전 | 0.10.6.0 · API15 · 설정 schema26/낚시 기록 schema2 유지 |
| [공개 Release](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/v0.10.6.0) | ID475507193 · draft=false/prerelease=false |
| 빌드·태그 소스 | `f3ea253017dfd5e2a50f71cbc0d5ca3b410be0c2` |
| 고정 후보 | `artifacts/share/0.10.6.0` |
| ZIP | `DuckbillFisher-0.10.6.0.zip` · 777,925바이트/7파일 |
| ZIP SHA256 | `d7c5e8dbb5bcb4548c3cfe692ca09fc61b361b6e95b784890cf6ddb1dc866ee3` |
| Plugin DLL SHA256 | `e71b313020fa4ab0acc50d9eb93044140b6be10c5f9da059049b2fea5a633098` |
| 고정 Release DLL | `DUCKBILL_ROOT/.cache/release-validation/0.10.6.0/DuckbillFisher.dll` |
| [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/48351920767) | 빌드 소스와 같은 SHA · success |
| 설치 원본 커밋 | `1ed07974e9bf2575a8feeab7b62e5d377e8f1581` · repo/release.json |
| [공용 동기화](https://github.com/PlatyDuckbill/DuckbillRepo/actions/runs/48352390979) | 수동 실행 success · `a763af7988dc3c6abf8e7afa9854319053f26efc` |

## 변경과 검수

- [영어 릴리스 요약](../../releases/0.10.6.0.md)과 내장 한영 안내·설치 화면의6항목을 맞췄다. 도감 자동 동기화/완료 후 새로 연 도감 닫기, 이동 방지3모드, 루어·밑밥 기록, 한 줄 기록 표/간결한 툴팁, 물고기 더블클릭 아이템 링크, 현재 낚시터 미수집 터주 알림 설정 이동을 안내한다. 기존19개 내장 안내를 보존하며 요청 무렵의 내장 시각은2026-12-09T16:36:15Z다.
- KR·글로벌·최소 지원15.0.3.6의 locked restore와 Release 빌드 경고0/오류0. 최소 지원 참조 산출물을 prepare-release.ps1로 고정했다. 추출7파일/빌드 출력 해시·DLL/위성 리소스/manifest의0.10.6.0/API15·내장 자료/고지7개·한영 전체1,235키와 형식 인자가 일치한다. 데이터·의존성·저장 형식은 바꾸지 않았다. 테스트는 추가/실행하지 않았다.
- 검증 도우미 `.cache/release-0.10.6.0/validate.ps1`과 결과 `.cache/release-build/0.10.6.0-validation.json`을 사용했다. 고정 ZIP/추출 DLL을 다시 빌드해 교체하지 않는다. 도감 개발본 `d2e05c9` 사용자 “잘되는 중”은 대표 정상 보고이며 이 ZIP의 실기 확인을 대신하지 않는다.

## 게시와 확인 대기

- 새 버전 태그/Release가 없음을 확인하고 정확한 소스의 Plogon 성공 뒤 태그/Release를 공개했다. 업로드 자산 digest/크기·태그 소스, 인증 없는 ZIP/체크섬/태그 아이콘 HTTP200과 원본 해시 일치를 확인한 다음 설치 JSON을 게시했다. 게시 영수증은 `.cache/release-0.10.6.0/published-DuckbillFisher.json`이다.
- 공용 동기화 성공 후 고정 커밋과 우회 인자 없는 실제 공유 [main/pluginmaster.json](https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json)의 HTTP200/Fisher22필드 일치를 확인했다. Calendar0.6.0.0/Tweak0.4.0.1과3개 항목을 보존했고 sources.lock의 원본 manifest SHA256·전체 필드도 일치한다. 근거는 `.cache/release-0.10.6.0/shared-verification.json`이다.
- **실기 대기:** 실제 설치 목록에서0.10.6.0 업데이트 후 `/dbfs` 첫/연속 도감 동기화와 새로 연 도감 닫기, 이동 방지3모드, 현재 루어 경과/재사용·다음 시전 분리, 타이머 최근 행·메인 한 줄 표/열 폭/스크롤, 목록 더블클릭 링크와 알림 체크 저장·한영/재로드를 확인한다. 각 기능의 개별 잔여는 [타이머](../fishing/TIMER-HISTORY.md)·[도감](../collection/GUIDE-SNAPSHOT.md)·[이동 계약](../native/GLOBAL-COMPAT.md)·[목록](../catalog/UI.md)·[알림](../alerts/SPAWN-ALERTS.md)에 유지한다.
