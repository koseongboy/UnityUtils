# UnityUtils

개인용 Unity 에디터 유틸리티 UPM 패키지 (Unity 6000.3 기준, Editor 전용, asmdef 없음).

## 설치
Package Manager → Add package from git URL:

```
https://github.com/koseongboy/UnityUtils.git
```

로컬 개발 시 `Packages/manifest.json`에 `"com.koseongboy.unityutils": "file:<경로>/UnityUtils"`.

## 기능
| 영역 | 기능 |
|---|---|
| Hierarchy | Alt+클릭으로 아이콘/색상 지정, 씬 이름 클릭 시 씬 목록 + 즐겨찾기(경로 툴팁), 컴포넌트 미니맵(Alt+클릭 시 해당 컴포넌트 창) |
| Project | 폴더 탭 바(드래그로 추가, 뒤로/앞으로, 검색창), Alt+클릭으로 아이콘/색상 지정, 폴더 내용/이름 기반 자동 아이콘 |
| Inspector | 선택 뒤로/앞으로 + 북마크 탭, 컴포넌트 별도 창, 다중 컴포넌트 복사/붙여넣기, 플레이모드 값 저장, `[Header]` 접기, `[ContextMenu]` 버튼(파라미터 지원) |

메뉴는 `Tools/UnityUtils/` 아래에 있습니다. 스타일 데이터는 `ProjectSettings/UnityUtilsStyleData.asset`에 저장됩니다.

설정 창: `Tools/UnityUtils/Settings`에서 기능별로 켜고 끌 수 있습니다(사용자별 EditorPrefs 저장).

## 안내
이 패키지는 독립적으로 직접 작성한 구현이며, 다른 Unity 에셋 및 그 제작자와 무관합니다. 아이콘은 Unity 내장 아이콘만 사용합니다. MIT 라이선스.

## 문서
- [수동 테스트 가이드](Documentation~/TESTING.md)
