# Script Lab for Roblox Studio

Studio 안에서 Luau 코드를 작성하고, 표준 Script / LocalScript / ModuleScript로 프로젝트에 추가하는 로컬 플러그인입니다.

## 기능
- Studio Plugins 툴바에 Script Lab 버튼 생성
- 도킹 가능한 Luau 코드 편집 패널
- 서버 Script → ServerScriptService
- 클라이언트 LocalScript → StarterPlayer > StarterPlayerScripts
- ModuleScript → ReplicatedStorage
- 유형별 예제 코드 불러오기
- 이름 중복 시 자동으로 번호를 붙여 새 스크립트 생성
- ChangeHistoryService 기록으로 Studio Undo 지원
- ScriptEditorService:UpdateSourceAsync()로 코드 저장

## 설치 방법
1. GitHub에서 `script-lab-studio-plugin.lua` 파일을 열고 Raw를 눌러 전체 코드를 복사합니다.
2. Roblox Studio에서 프로젝트를 엽니다.
3. Explorer에서 ServerStorage를 찾아 새 Script를 추가하고 이름을 `ScriptLabPlugin`으로 바꿉니다.
4. 새 Script의 기본 코드를 지우고 복사한 Lua 코드를 붙여넣습니다.
5. Explorer에서 해당 Script를 선택한 상태로 상단 **Plugins** 메뉴 → **Save as Local Plugin**을 선택합니다.
6. 확인 창에서 Save를 누릅니다. 로컬 플러그인이 설치되고 Script Lab 툴바 버튼이 나타납니다.
7. 원본 ServerStorage 안의 ScriptLabPlugin은 삭제해도 됩니다. 플러그인으로 저장된 사본은 별도로 실행됩니다.

Roblox 공식 안내: https://create.roblox.com/docs/studio/plugins

## 사용 방법
1. Plugins 탭에서 Script Lab 버튼을 눌러 편집 패널을 엽니다.
2. 드롭다운을 눌러 Script / LocalScript / ModuleScript 유형을 선택합니다.
3. 이름과 Luau 코드를 입력합니다.
4. **프로젝트에 스크립트 추가**를 누릅니다.
5. 생성된 스크립트가 Explorer에서 선택됩니다. 더블 클릭해 Script Editor에서 확인할 수 있습니다.
6. 일반 Script와 LocalScript는 Studio의 Play 테스트에서 실행을 확인합니다. ModuleScript는 다른 스크립트에서 require()로 불러 사용합니다.

## 실행 위치
- Script: ServerScriptService
- LocalScript: StarterPlayerScripts
- ModuleScript: ReplicatedStorage

Roblox의 권장 스크립트 위치 설명: https://create.roblox.com/docs/scripting/locations

## 안전 및 범위
- 이 플러그인은 Roblox Studio 프로젝트에 일반 Luau Script 인스턴스를 생성합니다.
- 실행 중인 게임 클라이언트에 코드를 주입하지 않습니다.
- `loadstring`, 외부 실행기, 메모리 조작, 게임 보안 우회 기능을 제공하지 않습니다.
- 새 스크립트는 사용자가 Studio의 Play 테스트를 시작하거나 ModuleScript를 require()할 때 일반 Roblox 실행 규칙에 따라 동작합니다.
