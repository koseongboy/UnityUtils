# 수동 테스트 가이드

Unity 6000.3 프로젝트에 패키지를 설치한 뒤 아래를 순서대로 확인합니다. 설치 직후 콘솔에 에러/경고가 없어야 합니다.

## Hierarchy
1. **아이콘/색상**: 오브젝트 행을 Alt+클릭 → 팔레트 팝업 → 아이콘/색상 선택. 행에 반영되고, 에디터 재시작 후에도 유지.
2. **씬 선택기**: 하이어라키 최상단 씬 이름 클릭 → 프로젝트의 모든 씬이 드롭다운으로 표시. 별 아이콘으로 즐겨찾기 등록(상단에 고정), 항목에 마우스를 올리면 경로 툴팁. 항목 클릭 시 씬 열기.
3. **컴포넌트 미니맵**: 오브젝트 행 오른쪽에 컴포넌트 아이콘 표시. 아이콘을 Alt+클릭 → 해당 컴포넌트만 보이는 작은 창. `Tools/UnityUtils/Hierarchy/Component Minimap`으로 켜고 끔.

## Project
1. **탭 바**: 창 상단 `+` 오른쪽의 `<` `>` 및 탭 영역. Project 창의 폴더를 탭 영역으로 드래그 → 탭 생성. 탭 클릭 시 해당 폴더로 이동, 우클릭 → Remove Tab.
2. **뒤로/앞으로**: 폴더를 몇 번 이동한 뒤 `<` `>`로 이동 기록을 따라 이동.
3. **검색**: 바 오른쪽 검색창에 입력 → 목록이 필터링.
4. **아이콘/색상**: 폴더/에셋을 Alt+클릭 → 팔레트.
5. **자동 폴더 아이콘**: Scripts, Prefabs, Textures 등 이름이거나 해당 파일이 절반 이상인 폴더에 자동 아이콘. `Tools/UnityUtils/Project/Auto Folder Icons`로 on/off.

## Inspector
1. **선택 기록**: 서로 다른 오브젝트를 차례로 선택 → 인스펙터 상단 `<` `>`로 이전/다음 선택 이동. 북마크는 선택을 끌어다 놓아 추가.
2. **컴포넌트 창**: 컴포넌트 헤더를 끌어내거나 하이어라키 미니맵 Alt+클릭 → 해당 컴포넌트만 담은 별도 창.
3. **복사/붙여넣기**: 컴포넌트 헤더의 복사 아이콘을 눌러 체크 → 다른 오브젝트 선택 → 인스펙터 하단 `Paste N components` 버튼. 값까지 복사되고 `Ctrl+Z`로 되돌려짐. Esc로 복사 선택 전체 취소.
4. **플레이모드 저장**: 플레이 모드에서 헤더의 저장 아이콘 클릭(초록색) → 값 수정 시 회색으로 복귀, 다시 저장 → 플레이 종료 후 값 유지. 프리팹 인스턴스는 프리팹 에셋에도 반영, 플레이 중 추가한 컴포넌트도 저장됨.
5. **`[Header]` 접기**: `[Header("X")]`가 있는 컴포넌트에서 헤더별로 접기/펼치기.
6. **`[ContextMenu]` 버튼**: `[ContextMenu("Name")]` 메서드가 인스펙터에 버튼으로 표시. 파라미터가 있으면 접이식 입력칸 + Invoke 버튼.

샘플 스크립트:

```csharp
using UnityEngine;

public class Sample : MonoBehaviour
{
    public int plain;
    [Header("Movement")] public float speed = 3f;
    [Header("Combat")] public int damage = 10;

    [ContextMenu("Ping")] void Ping() => Debug.Log("ping");
    [ContextMenu("Spawn")] void Spawn(int count, string tag) => Debug.Log($"{count} {tag}");
}
```

## 설정 창
`Tools/UnityUtils/Settings`에서 기능별 토글, 항목에 마우스를 올리면 설명 툴팁.

## 알려진 제한
- Unity 창이 비활성 상태면 인스펙터/툴바가 갱신되지 않습니다(Unity 동작).
- 하이어라키 아이콘/씬 이름 위치는 추정값이라 버전/테마에 따라 어긋날 수 있습니다.
- 다른 Unity 버전에서는 내부 API 리플렉션이 실패할 수 있으며, 실패 시 해당 기능만 조용히 비활성화됩니다.
