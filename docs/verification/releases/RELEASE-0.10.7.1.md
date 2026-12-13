# 0.10.7.1 · 어획 축하 알림 통합 보완

상태: 고정 Release 후보와 정확한 소스의 Plogon 검증을 완료했다. 공개 버전은0.10.7.0이며 새 태그와 비공개 Release 초안을 준비하고 공개/설치 JSON 게시 전 추가 실기 확인 방식을 기다린다.

## 범위와 안내

- 낚시의 순간의 물안개/실루엣/물보라와 금빛 연출·터주왕 구분·실제 어종 아이콘·등급/어종명 문구·노란 왕관, 두 테마 선택과 한 줄 미리보기/효과음 통합을 포함한다. 이전 일반 스타일은 같은 계열의 강화 연출로 이어받으며 schema30/백업 형식1은 유지한다. [기능별 근거](../alerts/SPAWN-ALERTS.md#낚시-물빛-강화와-미리보기-통합-개발본-2026-12-13).
- 사용자가 기존 업데이트 노트에 합치도록 요청해 내장 어획 축하 알림 항목을0.10.7.1로 올리고 기존5개 항목에 변경을 통합한다. 중복된0.10.7.0 내장 항목은 추가하지 않으며 더 이전 이력은 유지한다. 기존 공개0.10.7.0의 태그/ZIP/문서는 보존한다.
- [영어 통합 안내](../../releases/0.10.7.1.md)·내장 한영 리소스·csproj Changelog/설치 후보를 같은5개 항목으로 맞춘다. 내장 배포 요청 시각은2026-12-13T06:14:18Z이며 GitHub 공개 시각을 뜻하지 않는다.

## 검증과 게시 순서

- 완료: KR/글로벌/최소 지원15.0.3.6 locked restore·Release 빌드 경고0/오류0. prepare-release.ps1로 ZIP을 고정하고 추출7파일/빌드 출력 해시·버전/API15·한영1,282키/형식 인자·컴파일된 리소스 전체 값·내장 자료/고지7개·내장21개 통합 안내와 설치/GitHub 노트5항목 일치를 확인했다. 문서158개/로컬 링크801개·diff 검사도 통과했다.
- Plogon: 소스 f7ed28985ca062d6d03bdcfa88292381ccb9b73d의 [공식 빌드 점검49075839826](https://github.com/PlatyDuckbill/DuckbillFisher/actions/runs/49075839826)이 success다. 고정 후보 확인→새 태그/Release 공개→익명 다운로드/해시→설치 JSON→공용 실제 raw 확인이 남는다. 이전 Release의 실기 생략 지시를 이 후보의 확인 완료로 확대하지 않는다.
- 개발본 사용자 피드백과 고정 Release ZIP 검증은 구분한다. 새 낚시 정돈/문구/노란 왕관·한 줄 미리보기/효과음·실제 주변 어획/관계·저장/재로드의 실기와 기존 버전 잔여는 대기다. 테스트는 명시 요청이 없어 추가/실행하지 않는다.

## 고정 후보

- 소스: f7ed28985ca062d6d03bdcfa88292381ccb9b73d.
- ZIP: artifacts/share/0.10.7.1/DuckbillFisher-0.10.7.1.zip · 814486바이트/7파일.
- ZIP SHA256: 9dbed9e20800b5c3b1c66e11a97950596f3f5fffc5be79767680261375705f02.
- DLL SHA256: 76ca072610c73a9550e136ef8845d726e9c35dc6d9441685ea03e9cafda4c974.
- 추출 DLL: DUCKBILL_ROOT/.cache/release-validation/0.10.7.1/DuckbillFisher.dll.
- 검증 스크립트/보고: .cache/release-0.10.7.1/validate.ps1 · .cache/release-build/0.10.7.1-validation.json.
- ArtifactValidated=true, InGameVerified=false, SkipInGameApproved=false. 공개 직전 선택/결과를 이 고정 ZIP에 연결해 기록한다.

## 공개 전 준비

- 새 태그 v0.10.7.1은 검증 소스 f7ed28985ca062d6d03bdcfa88292381ccb9b73d를 가리킨다.
- [Release 초안](https://github.com/PlatyDuckbill/DuckbillFisher/releases/tag/untagged-d7cf5759f9dba5f01625) ID480146546에 통합 노트와 고정 ZIP/체크섬2개를 올리고 서버 digest/크기 일치를 확인했다. draft=true이며 공개 Release/설치 목록에는 아직 반영하지 않았다.
- 추가 고정 Release 실기 또는 생략 지시는 사용자 질문에 답변 대기다. 기존0.10.7.0의 생략 승인을 자동 적용하지 않는다. 후보 확인 전에는 공개 PATCH와 repo/release.json 갱신을 실행하지 않는다.
