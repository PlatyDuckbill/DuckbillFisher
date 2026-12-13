# 수집됨 자동 반영: 수첩 조회와 새 어종 등록

이 문서는 0.1.7.0의 수집됨 경로와 실제 결과다. 0.1.9.0의 자동 미수집 추가/collection v2 및 전체 목록 대조·홍룡 미수집만 필터 확인 결과는 [도감 목록 대조](GUIDE-SNAPSHOT.md)를 따른다.

갱신: 2026-10-16. Plugin 0.1.7.0 / KR Dalamud 15.0.3.6 / 게임 빌드 2026.10.06.0000.0000. **수첩 자동 조회·황금나비어 숨김·가라루파 신규 등록 반영 확인 / 세션 격리·추가 경계 검증 대기**.

## 범위

- 게임 어류도감 `FishGuide2`를 열면 검증 범위의 일반 어종을 조회한다. 열린 동안 1초 간격으로 갱신한다. True 관찰만 자동 수집됨으로 반영한다. False는 수첩 준비 완료를 보장하지 않으므로 Unknown을 유지한다. 자동 미수집 판정은 아직 구현하지 않았다.
- 도감을 닫아도 같은 세션의 수집됨 관찰을 유지한다. 새 어종의 도감 등록 로그를 받으면 수첩을 다시 열지 않고 갱신하도록 구현했다. 실제 이벤트 전달/매개변수와 화면 반영은 인게임 대조가 필요하다.
- 수동 지정이 자동 관찰보다 우선한다. 지정을 해제하면 자동 수집됨 또는 미확인으로 돌아간다. 자동 관찰과 수동 기록은 서로 덮어쓰지 않는다.
- 수집한 어종 숨기기·수집됨만 보기 등에 자동 관찰을 반영한다. 미수집만 보기는 현재 명시적인 수동 미수집에만 해당한다. 일반적인 False를 미수집으로 확정하지 않는다.
- 자동 관찰은 디스크에 저장하지 않는다. 로그아웃·준비 상실·캐릭터 변경 시 세션과 함께 비운다. 재로드 후 수첩을 열어 다시 조회한다. 즐겨찾기/수동 기록은 기존 설정 스키마 1을 유지한다.

## 한섭 근거

개발용 `.cache/collection-audit/` 도구로 현재 게임의 LogMessage 시트를 읽었다. 게임 파일이나 설정을 변경하지 않았다. 설치 Mono.Cecil로 공개 로그 API와 숫자 매개변수 타입을 확인했다.

| 대상 | 확인 내용 |
|---|---|
| `IChatGui.LogMessage` | `OnLogMessageDelegate(ILogMessage)` 공개 이벤트 |
| `ILogMessage` | LogMessageId, ParameterCount, Parameters 제공. 객체는 콜백 안에서만 유효 |
| `SeStringParameter` | IsString, UIntValue로 숫자 매개변수를 구분 가능 |
| KR LogMessage 1114 | 어류도감 등록 문구, `<sheet(Item,lnum1,0)>` 매크로. 첫 숫자 인자를 Item ID로 해석 |
| KR LogMessage 3545 | GatheringSubCategory 참조. 같은 어류도감 문구지만 일반 어종 등록으로 처리하지 않음 |

런타임에서도 1114행의 매크로 전체가 조사한 KR 원문과 같은지 확인한다. 문자열은 사용자 문구/번역 대상이 아닌 입력 계약이다. 맞지 않으면 등록 이벤트 반영만 비활성화하고 수첩 조회는 유지한다. 원시 숫자는 실제 FishParameter→Item의 유일한 매핑과 맞을 때만 반영하며 HQ/다른 ID를 추측해 변환하지 않는다. 이 매개변수 해석은 실제 이벤트에서도 대조해야 한다.

네이티브 수첩 조회는 기존 [어댑터 근거](../native/FISH-NATIVE.md)의 정확한 빌드·DLL 해시/MVID·Framework 스레드·같은 ContentId·IsLoaded·FishGuide2 표시 가드를 유지한다. Resolved·Item 참조·IsInLog·ID 1~1522 조건을 공유한다. 포인터/오프셋·추가 후크·게임 입력은 도입하지 않았다. 수첩 표시/IsLoaded만으로 전체 데이터 준비를 확정한 것은 아니며 다른 캐릭터의 실제 상태 대조는 여전히 필요하다.

## 처리와 진단

- FishPreferences의 현재 세션을 기준으로 관찰을 격리한다. 목록은 서로 다른 세션의 수동/자동 snapshot을 섞지 않는다.
- 로그 콜백에서는 등록 로그의 숫자 Item ID와 세션/단조 시각만 복사한다. ILogMessage·매개변수 객체·메시지/캐릭터 이름은 보관하지 않는다. 최대 64건 큐를 두며 다른 세션 또는 5초 넘은 요청은 폐기한다. Framework에서 250ms 간격으로 처리한다.
- 시트 매핑은 행 변경 시만 갱신한다. 도감 네이티브 조회는 Framework에서 수행하고 Draw에는 넣지 않는다. 수집 집합이 바뀐 경우만 관찰 revision을 올려 필터를 다시 계산한다.
- 네이티브 포인터 오류를 관리 예외 처리로 복구할 수 있다고 가정하지 않는다. 공개 API/시트 조회의 관리 예외 안내는 별도다.
- 목록 진단의 수동 상태 구역은 `MVP-01/preferences/v2`, 새 자동 구역은 `MVP-04/collection/v1`이다. 자동 수집 수·대상 수·조회 횟수·마지막 조회의 False/Unknown 수·등록 이벤트/적용 수·마지막 Item/FishParameter ID·처리 시각/이유를 기록한다. False 개수는 마지막 수첩 조회 표본이며 자동 미수집 수가 아니다. ContentId/이름은 포함하지 않는다.

## 실행한 빌드와 검사

```powershell
dotnet run --project .cache/collection-audit/collection-audit.csproj
pwsh -NoLogo -NoProfile -File .cache/inspect-collection-events.ps1
dotnet build src/DuckbillFisher.Plugin/DuckbillFisher.Plugin.csproj --no-restore -c Debug `
  "-p:DalamudLibPath=${env:DALAMUD_HOME}/" `
  "-p:OutputPath=${env:DUCKBILL_ROOT}/.cache/mvp04-collection-build/"
pwsh -NoLogo -NoProfile -File scripts/check-localization.ps1
```

- 별도 Debug 빌드와 사용자 언로드 후 OutputPath를 뺀 정규 Debug 빌드: 경고 0 / 오류 0.
- 실제 주 DLL 157696바이트·어셈블리 0.1.7.0, Core/한국어 DLL 존재와 manifest를 확인했다.
- 한국어/영어 리소스 168키와 형식 인자 일치.
- 테스트를 추가/실행하지 않았다. 과거 Core 601개 통과를 이번 자동 수집 동작의 검증으로 표시하지 않는다.
- 원격 게시/배포는 하지 않았다. 자동 수집 판정은 개발 버전의 인게임 검증 대기다.

## 게임 확인 순서

1. 같은 개발 DLL 경로의 0.1.7.0을 로드한다. 목록 필터는 전체, 즐겨찾기/상세 조건 제한은 필요에 따라 해제한다.
2. 황금나비어(194)와 홍룡(696)의 수동 지정을 해제한다. 게임 어류도감을 열고 1초 뒤 황금나비어의 게임 자동 확인이 수집됨인지 본다. 기존 정답과 같다면 홍룡은 미확인이다. 현재 실제 수집 여부가 달라졌다면 게임 수첩을 기준으로 대조한다.
3. 도감을 닫고 수집한 어종 숨기기로 바꾼다. 자동 수집된 황금나비어가 빠지고 미확인 어종은 남아야 한다. 목록 진단에서 Caught/Scans와 RegistrationContract를 확인한다.
4. 가능할 때 어류도감을 닫은 상태에서 아직 도감에 등록하지 않은 쉬운 어종을 실제로 낚는다. 게임의 도감 등록 메시지와 자동 수집 반영/숨김을 대조한다. 이미 잡은 어종의 반복 어획은 신규 등록 이벤트 검증이 아니다. 목록 진단의 RegistrationMessages/AppliedRegistrations/LastLogItem/LastLogFish를 받는다.
5. 수동 미수집 지정은 자동 결과와 별개로 남고, 수동 해제 시 자동 수집됨으로 돌아가는지 확인한다. 로그인/다른 캐릭터 전환 시 이전 자동 집합/등록 대기 요청이 섞이지 않아야 한다. 재로드 후 자동 관찰을 다시 준비하는지도 확인한다.

수첩 조회·수집 숨김·새 등록·세션 격리·언어 전환은 실제 결과를 받은 뒤 각각 판정한다. 습득 이벤트 전달이 다르면 복사한 진단의 ID/숫자만 근거로 보완하며 미수집으로 임의 처리하지 않는다.

## 실제 한섭 보고서: 수첩 자동 조회/집계

사용자가 0.1.7.0 재로드 후 보낸 목록 진단의 핵심 값이다. 긴 원본/미해결 행 목록과 이미 확인한 지도/조건 출력은 반복해서 보관하지 않는다.

```text
Plugin: 0.1.7.0
Ready=True; Editable=True; Session=1; Favorites=1
ManualCaught=0; ManualUncaught=0
CollectionFilter=All; FavoritesOnly=False; Sort=0; Displayed=10
StorageError=none
Session=1; Caught=738; Eligible=1517; GuideVisible=True
Scans=40; RawFalse=779; UnknownReads=0; RegistrationContract=True
RegistrationMessages=0; AppliedRegistrations=0; LastLogItem=0; LastLogFish=0
LastTrigger=GuideScan; SampledAtSeconds=65.472; Status=CollectionPositiveOnly
AutomaticUncaught=Unknown; ObservationsPersisted=False
```

- 수동 기록 0건 상태에서 자동 수집됨 집합 738종이 생성됐다. 738 + 779 = 1517로 조회 대상 전체의 표본 집계가 맞으며 Unknown 조회는 0건이다. False 779종을 자동 미수집으로 전환하지 않는 계약도 보고서에서 유지됐다.
- 도감 표시 상태에서 40회 갱신됐고 등록 로그의 설치본 매크로 계약도 통과했다. 설정 편집 가능/저장 오류 없음과 즐겨찾기 1건을 확인했다.
- 보고서의 필터는 All이었다. 이후 수동 지정을 해제한 황금나비어가 수집한 어종 숨기기에서 사라지는지 물었고 사용자가 ‘사라짐’이라고 응답했다. 이 대표 어종의 자동 수집 상태에 따른 숨김 동작은 통과로 기록한다. 전체 어종별 수집 정답을 대조한 것으로 확대하지 않는다.
- 등록 이벤트 0건은 오류를 뜻하지 않는다. 새 어종 습득·등록이 관찰되지 않은 상태여서 습득 순간 갱신은 아직 미검증이다. RegistrationContract=True를 실제 이벤트 수신 검증과 혼동하지 않는다.
- 다른 캐릭터/재접속·수동 우선순위·언어 전환도 이 보고서로 확정하지 않는다. 이번 반영은 문서 변경이며 빌드/테스트는 재실행하지 않았다.

## 실제 한섭 보고서: 가라루파 신규 등록

사용자는 가라루파로 신규 등록 실험을 진행하고 다음 결과를 보냈다. 한섭 시트의 FishParameter 395 / Item 12809 매핑과 일치한다.

```text
Plugin: 0.1.7.0
Ready=True; Editable=True; Session=1; Favorites=1
ManualCaught=0; ManualUncaught=0
CollectionFilter=All; FavoritesOnly=False; Sort=0; Displayed=1
Session=1; Caught=739; Eligible=1517; GuideVisible=False
Scans=349; RawFalse=779; UnknownReads=0; RegistrationContract=True
RegistrationMessages=1; AppliedRegistrations=1; LastLogItem=12809; LastLogFish=395
LastTrigger=RegistrationLog; SampledAtSeconds=634.559; Status=CollectionPositiveOnly
AutomaticUncaught=Unknown; ObservationsPersisted=False
```

- 도감이 닫힌 상태의 신규 등록 이벤트 1건 수신·1건 적용, 정확한 Item→FishParameter 연결과 자동 수집 수 738→739 증가를 확인했다. 수동 기록은 0건이며 마지막 갱신 이유가 RegistrationLog라 수동 지정이나 이후 도감 재조회로 대체한 결과가 아니다. 이 대표 어종의 신규 등록 자동 반영을 통과로 기록한다.
- RawFalse=779는 직전 도감 조회의 표본이다. 등록 이벤트는 수집됨 집합만 갱신하므로 그대로 남는 것이 정상이며, 최신 자동 수집 수와 합쳐 같은 시점의 전체 집계로 해석하지 않는다.
- 필터는 All이므로 이 보고서에서 가라루파가 실제로 숨겨진 화면까지 확인한 것은 아니다. 공통 숨김 경로는 앞선 황금나비어 응답으로 확인했다. 이벤트 처리의 정확한 지연 시간도 이 보고서만으로 측정하지 않는다.
- 남은 범위는 로그아웃·재접속/다른 캐릭터 격리, 수동 우선순위·언어 전환 등 추가 경계와 자동 미수집/전체 수첩 준비 판정이다. 최초 조회/황금나비어 숨김/가라루파 첫 등록 실험을 반복 요청하지 않는다.
- 이번 결과 반영은 문서 변경이며 DLL 수정·빌드·테스트는 하지 않았다.

## 어종 아이템 툴팁 수집 체크 개발본 (2026-12-13)

- 사용자 요청: 게임 기본 아이템 툴팁의 아이콘 오른쪽 아래에 예시처럼 수집 체크를 표시한다. `FishTooltipCollection`은 `NativeFishCollectionReader.Supports`와 일반 Item/유일 매핑을 통과한 어종만 색인하고, 공개 `IGameGui.HoveredItem`을 `ItemUtil.GetBaseId`로 연결한다. 기존 `FishPreferencesView.Collection`의 수동 우선·현재 관찰·같은 캐릭터 저장값을 그대로 사용하며 Caught에만 금색 체크를 그린다. Unknown을 미수집으로 확정하거나 게임 도감 상태를 변경하지 않는다.
- API/구조 근거: 설치 KR wasdcxz15.0.4.1·글로벌 goatcorp15.0.4.0의 공개 API/필드 메타데이터와 IL을 대조했다. `HoveredItem`은 Dalamud가 활성 ItemDetail agent의 `ItemId`를 복사하고 mouse-out에서0으로 비운 값이다. `AddonItemDetail.ItemIcon`은 양쪽 모두 private이므로 접근하지 않는다. 공개 `HeaderGroup`의 노드 목록 소속과 그 아래 유일한 `ComponentType.Icon`의 owner/아이콘 ID를 확인한다. 노드 수/할당량·준비/표시·부모 체인·좌표/크기/변환이 실패하면 해당 체크만 생략한다. `NativeFishTooltipReader`는 Framework 콜백 안에서만 포인터를 읽고 위치/크기/상태를 관리 값으로 복사한다. 자체 시그니처·오프셋·네이티브 쓰기·게임 입력/명령·런타임 HTTP는 추가하지 않았다.
- 고정 소스: [KR AddonItemDetail](https://github.com/dal4kr/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Client/UI/AddonItemDetail.cs), [글로벌 AddonItemDetail](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/AddonItemDetail.cs), [KR AtkComponentIcon](https://github.com/dal4kr/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentIcon.cs), [글로벌 AtkComponentIcon](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Component/GUI/AtkComponentIcon.cs), [Dalamud GameGui](https://github.com/goatcorp/Dalamud/blob/12e318c1936e449e5883faa61214eb2ced478349/Dalamud/Game/Gui/GameGui.cs). ClientStructs는 [MIT](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/LICENSE)이며 소스/에셋을 복제하지 않고 기존 설치 참조의 공개 멤버만 소비했다. 체크는 ImGui 선으로 직접 그린다.
- 수명/표시: Draw는 관리 표본만 읽고 현재 캐릭터 세션·수집 판정·단조150ms 신선도를 다시 확인한다. 체크 크기/위치는 실제 아이콘 화면 크기를 따르며 플러그인 UI 배율/테마와 분리한다. 호버 항목 변경과 ItemDetail 생성/폐기에서 이전 표본을 비우고 언로드에서 Framework·호버·lifecycle·Draw 구독을 해제한다. 새 설정/저장 형식/번역 문자열은 추가하지 않았다.
- 검사: KR 별도→글로벌 별도→KR 정규 Debug 경고0/오류0, 한영1,282키/형식 인자 일치. 양쪽 사용 멤버408개 대조 Breaking0/Uncovered0, 기존 UI 루트 크기 Review3이며 사용 중인 새 필드의 차이는 없었다. 근거는 `.cache/item-collection/metadata.json`·`kr-global.json`이다. 설치 ULD 추가 점검 도우미 실행은 Windows 보안의0x800700E1 차단으로 중단했으며 우회하지 않았다. 테스트는 요청이 없어 추가/실행하지 않았다. 게임 실기·푸시/배포는 하지 않았다.
- 실기 대기: 정규 개발 DLL을 로드하고 (1) 도감을 한 번 동기화한 뒤 수집 어종의 소지품/채팅 링크 툴팁에 금색 체크가 아이콘 오른쪽 아래에 표시되는지, (2) 미수집·미확인·일반 비어종 아이템으로 바꾸면 체크가 사라지는지, (3) 빠른 호버 전환/툴팁 닫기·게임 UI 숨김/배율·다른 위치와 재로드에서 잔상이 없는지 확인한다. 수동 수집/미수집 보정과 해제·NQ/HQ/소장품·상점/보관함 경로·글로벌은 각각 대기다. 아이콘 ID/구조가 일치하지 않는 경로는 체크를 생략한다.
- 가시성 후속 보강(같은 날): 사용자가 기존 체크의 가시성이 부족하다고 보고했다. 체크 자체를 가로11→12·세로8→9px, 선 두께2.5→3.4px로 키우고 색을 밝은 금색으로 바꿨다(40px 아이콘 기준). 밝거나 복잡한 어종 그림에서도 구분되도록 불투명한 짙은 원형 바탕·금색 테두리를 추가했으며 배지는 아이콘 오른쪽 아래 경계 안에 둔다. 수집 판정·관찰·수명은 유지한다. KR 별도→정규 Debug 경고0/오류0·리소스/문서 검사 통과, 테스트는 추가/실행하지 않았다. 보강한 모습의 밝은/어두운 아이콘·게임 UI 배율별 가시성은 실기 대기다. 이번에는 게임 API 변경이 없어 글로벌 참조 재빌드/멤버 재대조는 하지 않았다.
- 예시 모양으로 재조정(같은 날): 사용자는 원형 배지 대신 처음 보낸 게임 기본 체크에 최대한 가까운 모습을 요청했다. 배지 바탕/원형 테두리를 제거하고 아이콘 오른쪽 아래에 작은 금색 체크만 두었다. 어두운 금색 가장자리·황금색 본체·윗면의 연노랑 선으로 예시의 입체감을 근사한다. 게임 텍스처 자체를 재사용한 것은 아니며 ImGui 선으로 그린 모습이다. KR 별도→정규 Debug 경고0/오류0·한영1,282키/문서 검사 통과, 테스트는 추가/실행하지 않았다. 실제 예시와의 모양/위치·게임 UI 배율별 비교는 대기다.
- 모서리 여백 보완(같은 날): 사용자가 어종 툴팁에 체크가 실제 표시된 화면을 제공하고 아이콘 바깥으로 나가려는 느낌을 보고했다. 기존 좌표는5px 외곽선의 반폭을 고려하면 오른쪽/아래에 약0.5px 돌출할 수 있어 체크 전체를 왼쪽·위로3px씩 옮겼다(40px 아이콘 기준, 실제 아이콘 배율 적용). 모양·크기·색과 수집 판정은 유지한다. KR 별도→정규 Debug 경고0/오류0·한영1,282키/문서 검사 통과, 테스트는 추가/실행하지 않았다. 보완한 위치의 실제 게임 확인은 대기이며 앞선 화면을 미수집/Unknown·호버 전환/배율/재로드의 확인으로 확대하지 않는다.

### 게임 원본 체크 이미지와 배치 사용 (같은 날)

- 사용자 추가 화면에서 수동으로 그린 체크의 모습에 다시 불만이 있어 선/색 근사를 없앴다. 설치 KR/글로벌 `ItemDetail.uld`를 Lumina 공개 API로 읽어 기본 수집 체크가 그룹18→이미지19, parts8/part0, `ui/uld/RecipeNoteBook.tex`의(64,30)20×20영역임을 확인했다. 텍스처는88×132이며 두 클라이언트가 같다. 헤더17 아래 아이콘32는(15,14)44×48, 체크 그룹18은(42,42)20×20이다. 실제 아이콘 그림보다 큰 컴포넌트 경계에 수동 좌표를 맞추던 방식은 더 이상 사용하지 않는다. 차단된 기존 실행 파일을 재실행/변경하거나 보안 설정을 바꾸지 않고 설치 Lumina DLL을 통한 읽기 전용 PowerShell 자료 검사로 확인했다.
- `FishTooltipCheckImage`가 Framework에서 설치 ULD와 텍스처를1회 읽어 노드 연결·경로·영역/크기를 검사하고 UV를 관리 값으로 만든다. 게임 파일이나 이미지를 플러그인/Git에 복제하지 않는다. 런타임 파일 해시/빌드 허용 목록은 없다. 자료 실패에는 체크만 생략한다. `ITextureProvider.GetFromGame`의 공유 텍스처는 Dalamud가 관리하고 `GetWrapOrDefault`의 프레임 안 유효 래퍼만 사용한다.
- `NativeFishTooltipReader`는 기존 어종/아이콘 계약에 더해 `CollectedImageGroup`의 노드 목록 소속·헤더 부모·이미지 자식·parts/part ID·UV/크기·반전 플래그를 대조한다. 기본 체크가 이미 보이면 추가 표시를 생략한다. 숨겨진 노드의 지난 화면 좌표 대신 현재 표시 중인 헤더 변환과 게임이 가진 그룹/이미지의 로컬 좌표·크기로 위치를 계산한다. 비정상 배율/회전·좌표·루트 범위는 해당 표시만 끈다. 포인터는 Framework 콜백 안에만 있고, Draw는 관리 표본과 원본 텍스처 영역만 사용한다. 수동 inset·배지·직접 그린 선은 제거했다.
- 공개 필드 근거: [KR AtkImageNode](https://github.com/dal4kr/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Component/GUI/AtkImageNode.cs), [글로벌 AtkImageNode](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Component/GUI/AtkImageNode.cs), [KR AtkUldPart](https://github.com/dal4kr/FFXIVClientStructs/blob/a4ca471dab04374a13821aaaba1fdf953dd19322/FFXIVClientStructs/FFXIV/Component/GUI/AtkUldPart.cs), [글로벌 AtkUldPart](https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Component/GUI/AtkUldPart.cs), [Dalamud 공유 텍스처 계약](https://github.com/goatcorp/Dalamud/blob/12e318c1936e449e5883faa61214eb2ced478349/Dalamud/Plugin/Services/ITextureProvider.cs). ClientStructs의 MIT와 앞선 고정 revision을 따르는 API 소비이며 외부 소스 코드를 복제하지 않았다. 게임 에셋은 설치 클라이언트에서 읽으며 별도 배포하지 않는다.
- 검사: KR 별도→글로벌 별도→KR 정규 Debug 경고0/오류0·한영1,282키/문서 검사 통과. 양쪽 사용 멤버431개 Breaking0/Uncovered0·기존 UI 루트 크기 Review3. 근거는 `.cache/item-collection/native-image-kr-global.json`이며 원본 atlas의 금색 체크도 시각 확인했다. 테스트는 추가/실행하지 않았고 게임 실기·푸시/배포는 하지 않았다.
- 실기 대기: 정규 DLL을 재로드하고 이전에 제시한 어종 툴팁에서 체크가 한 개의 게임 기본 이미지로 표시되는지 비교한다. 원래 예시와 질감/배치, 기본 체크가 있는 다른 아이템과의 중복 부재·게임 UI 배율·호버 전환/닫힘·미수집/Unknown·재로드·글로벌은 각각 대기다. 표시가 안 되면 수집 상태와 `FishTooltipCheckImageUnavailable` 진단부터 확인한다.
- KR 대표 확인: `cf3d60c` 정규 개발 DLL 안내 뒤 사용자가 “좋은듯. 배포 시작”으로 원본 체크의 모습에 긍정 보고하고 배포를 요청했다. 현재 KR 어종 툴팁의 원본 체크 이미지/배치에 대한 대표 확인으로 기록한다. 위 중복/미수집/Unknown·호버/배율/재로드·글로벌을 개별 완료로 확대하지 않는다. 고정 Release ZIP의 확인은 [0.10.8.0 배포 기록](../releases/RELEASE-0.10.8.0.md)에서 별도 관리한다.
