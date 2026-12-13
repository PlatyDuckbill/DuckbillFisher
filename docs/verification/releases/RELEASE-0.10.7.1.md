# 0.10.7.1 · 어획 축하 알림 통합 보완

게시: 2026-12-13T06:26:57Z / 2026-12-13 15:26:57 KST. 사용자의 배포 진행 지시에 따라 추가 고정 Release 실기는 생략하고 공개·설치 목록 갱신을 완료했다. `InGameVerified=false`, `SkipInGameApproved=true`로 기록한다. 빌드·ZIP/리소스 검사 및 게시 확인과 실제 어획/연출·설치 동작 확인은 구분하며 이전 미확인은 유지한다.

| 항목 | 값 |
|---|---|
| 버전 | 0.10.7.1 · API15 · 설정 schema30/낚시 기록 schema2 |
| [공개 Release](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/v0.10.7.1) | ID480146546 · draft=false/prerelease=false |
| 빌드·태그 소스 | `f7ed28985ca062d6d03bdcfa88292381ccb9b73d` |
| 고정 후보 | `artifacts/share/0.10.7.1` |
| ZIP | `DuckbillFisher-0.10.7.1.zip` · 814,486바이트/7파일 |
| ZIP SHA256 | `9dbed9e20800b5c3b1c66e11a97950596f3f5fffc5be79767680261375705f02` |
| Plugin DLL SHA256 | `76ca072610c73a9550e136ef8845d726e9c35dc6d9441685ea03e9cafda4c974` |
| 고정 Release DLL | `DUCKBILL_ROOT/.cache/release-validation/0.10.7.1/DuckbillFisher.dll` |
| [Plogon](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49075839826) | 빌드 소스와 같은 SHA · success |
| 설치 원본 커밋 | `036eb6d37739e2869d04ff6618bb579de82f0777` · repo/release.json |
| [공용 동기화](https://github.com/PlatyDuckbill/DuckbillRepo/actions/runs/49076728425) | 수동 실행 success · `08026cd1ff5cab0d2a4d65aae0f97992252c45c4` |

## 범위와 안내

- 낚시의 순간의 물안개/실루엣/물보라와 금빛 연출·터주왕 구분·실제 어종 아이콘·등급/어종명 문구·노란 왕관, 두 테마 선택과 한 줄 미리보기/효과음 통합을 포함한다. 이전 일반 스타일은 같은 계열의 강화 연출로 이어받으며 schema30/백업 형식1은 유지한다. [기능별 근거](../alerts/SPAWN-ALERTS.md#낚시-물빛-강화와-미리보기-통합-개발본-2026-12-13).
- 사용자가 기존 업데이트 노트에 합치도록 요청해 내장 어획 축하 알림 항목을0.10.7.1로 올리고 기존5개 항목에 변경을 통합한다. 중복된0.10.7.0 내장 항목은 추가하지 않으며 더 이전 이력은 유지한다. 기존 공개0.10.7.0의 태그/ZIP/문서는 보존한다.
- [영어 통합 안내](../../releases/0.10.7.1.md)·내장 한영 리소스·csproj Changelog/설치 후보를 같은5개 항목으로 맞춘다. 내장 배포 요청 시각은2026-12-13T06:14:18Z이며 GitHub 공개 시각을 뜻하지 않는다.

## 검증과 게시

- 완료: KR/글로벌/최소 지원15.0.3.6 locked restore·Release 빌드 경고0/오류0. prepare-release.ps1로 ZIP을 고정하고 추출7파일/빌드 출력 해시·버전/API15·한영1,282키/형식 인자·컴파일된 리소스 전체 값·내장 자료/고지7개·내장21개 통합 안내와 설치/GitHub 노트5항목 일치를 확인했다. 검증 스크립트/보고는 `.cache/release-0.10.7.1/validate.ps1`·`.cache/release-build/0.10.7.1-validation.json`이다. 테스트는 명시 요청이 없어 추가/실행하지 않았다.
- 정확한 배포 소스의 Plogon 성공 뒤 기존 태그 `v0.10.7.1`에 연결된 Release 초안 ID480146546을 공개했다. 업로드 자산 digest/크기·태그 소스, 인증 없는 ZIP/체크섬/태그 아이콘 HTTP200과 원본 해시 일치를 확인한 다음 `repo/release.json`을 커밋·푸시했다. 게시 영수증은 `.cache/release-0.10.7.1/published-DuckbillFisher.json`이다.
- 공용 동기화 성공 후 고정 커밋(`08026cd1ff5cab0d2a4d65aae0f97992252c45c4`)과 우회 인자 없는 실제 공유 [main/pluginmaster.json](https://raw.githubusercontent.com/PlatyDuckbill/DuckbillRepo/main/pluginmaster.json)의 HTTP200/Fisher22필드 일치를 확인했다. Tweak0.5.1.0/Calendar0.6.0.0/Dock0.1.0.1과4개 항목을 보존했고 `sources.lock.json`의 원본 manifest SHA256·전체 필드도 일치한다. 근거는 `.cache/release-0.10.7.1/shared-verification.json`이다.

## 확인 대기

- 개발본 사용자 피드백·고정 Release ZIP 검증과 실제 설치/게임 동작은 구분한다. 실제 저장소 업데이트·새 낚시 정돈/문구/노란 왕관·한 줄 미리보기/효과음·실제 주변 어획/관계·저장/재로드의 실기와 기존 버전 잔여는 대기다.

## 배포 후 실제 어획 미표시 보고 (2026-12-13)

- 사용자와 지인이 배포 후 사용했고 미리보기는 정상이나, 지인의 붉은꼬리 좀비 어획이 본인/관측자 모두 전체 설정에서 배너로 나오지 않았다고 보고했다. 사용자의 직접 어획은 아니었다는 정정을 반영한다. 실제 어획 정상 확인으로 기록하지 않는다.
- KR 정상 월드를 IsPublic 조건으로 제외하던 원인을 찾아 개발본에서 보완했다. 공개0.10.7.1의 고정 ZIP/태그는 유지하며 수정본의 인게임 수신 확인은 대기다. [원인·수정·확인 순서](../alerts/SPAWN-ALERTS.md#kr-실제-어획-배너-누락-보완-2026-12-13).
