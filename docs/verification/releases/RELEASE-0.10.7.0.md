# 0.10.7.0 · 어획 축하 알림

게시: 2026-12-12T07:48:09Z / 2026-12-12 16:48:09 KST. 사용자의 “일단 이대로 배포” 지시에 따라 현재 개발본을 배포하고 추가 고정 Release 실기는 생략했다. `InGameVerified=false`, `SkipInGameApproved=true`로 기록한다. 빌드·ZIP/리소스 검사와 실제 어획/연출 확인은 구분하며 이전 미확인은 유지한다.

| 항목 | 값 |
|---|---|
| 버전 | 0.10.7.0 · API15 · 설정 schema30/낚시 기록 schema2 |
| [공개 Release](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/v0.10.7.0) | ID479265605 · draft=false/prerelease=false |
| 빌드·태그 소스 | `65f14b67f6c4fe9d97cfc64779854005f40509bb` |
| 고정 후보 | `artifacts/share/0.10.7.0` |
| ZIP | `DuckbillFisher-0.10.7.0.zip` · 806,688바이트/7파일 |
| ZIP SHA256 | `8ef847fe6d3fe013b03e1a83e505ede164b525b0edd9dff9b7614d83e8a81498` |
| Plugin DLL SHA256 | `7e020ef789749bd8bd6a92fcae50731f1043f07800c189d35cd30827ffb10fb8` |
| 고정 Release DLL | `DUCKBILL_ROOT/.cache/release-validation/0.10.7.0/DuckbillFisher.dll` |
| [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/48948751422) | 빌드 소스와 같은 SHA · success |
| 설치 원본 커밋 | `d1dd5fbdbce05495bff205dad52f8d2a0841107d` · repo/release.json |
| [공용 동기화](https://github.com/PlatyDuckbill/DuckbillRepo/actions/runs/48948916385) | 수동 실행 success · `d11affc292205dbac88bc3db69393bf126c72d87` |

## 변경과 검수 범위

- [영어 안내](../../releases/0.10.7.0.md), 내장 한영 안내와 설치 화면을 어획 배너·표시 대상·일반/강렬 연출·크기/위치 미리보기·시스템 축하음의5항목으로 맞췄다. 기존 내장 안내는 보존하고 내장 시각은 배포 요청 무렵인2026-12-12T07:43:10Z를 사용한다.
- 설정은schema30이며 이전 설정/백업은 기본값으로 이어받는다. 낚시 기록schema2와 내장 데이터/의존성은 유지한다. 폐기한 개발 스타일1/2는 금빛 업적으로 이행한다. [제품 범위](../../product/PRODUCT.md)·[설정 호환](../../product/SETTINGS-BACKUP.md).
- KR·글로벌·최소 지원15.0.3.6의 locked restore와 Release 빌드 경고0/오류0. 최소 지원 참조 산출물을 `prepare-release.ps1`로 고정했다. 추출7파일/빌드 출력 해시·DLL/위성 리소스/manifest의0.10.7.0/API15·내장 자료/고지7개·한영 전체1,282키와 형식 인자가 일치한다. 기존20개 내장 안내를 보존했다. 테스트는 추가/실행하지 않았다.
- 검증 도우미 `.cache/release-0.10.7.0/validate.ps1`과 결과 `.cache/release-build/0.10.7.0-validation.json`을 사용했다. 고정 ZIP/추출 DLL을 다시 빌드해 교체하지 않는다.

## 게시

- 정확한 배포 소스의 Plogon 성공 뒤 새 태그/Release를 공개했다. 업로드 자산 digest/크기·태그 소스, 인증 없는 ZIP/체크섬/태그 아이콘 HTTP200과 원본 해시 일치를 확인한 다음 설치 JSON을 게시했다. 게시 영수증은 `.cache/release-0.10.7.0/published-DuckbillFisher.json`이다.
- 공용 동기화 성공 후 고정 커밋과 우회 인자 없는 실제 공유 [main/pluginmaster.json](https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json)의 HTTP200/Fisher22필드 일치를 확인했다. 처음에는 이전 버전의 캐시가 응답했으며 새 버전 반영 뒤 완료 처리했다. Tweak0.5.1.0/Calendar0.6.0.0/Dock0.1.0.1과4개 항목을 보존했고 sources.lock의 원본 manifest SHA256·전체 필드도 일치한다. 근거는 `.cache/release-0.10.7.0/shared-verification.json`이다.

## 확인 대기

- 개발 미리보기에서 효과음 가청/A 선호는 사용자 보고이며 고정 ZIP의 실기를 뜻하지 않는다. 새 파란 물고기/금빛 강렬과 일반/강렬·배율·좁은 폭/한영, 실제 주변 어획/관계 필터/경과·동시 표시, System 음량/음소거·재로드/백업 복원은 [알림 확인 기록](../alerts/SPAWN-ALERTS.md#파란-물고기-포획과-금빛-강렬-정리-2026-12-12)에 유지한다.
- 실제 설치 목록의 업데이트와 첫 실행/저장/한영·이전 공개판 도감/타이머·이동 방지 등 잔여는 배포로 완료 처리하지 않는다.
