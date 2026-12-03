# Script Lab — Chrome / Edge 확장 프로그램

사용자가 직접 작성한 JavaScript 코드를 격리된 Worker에서 실행하고 `console.log` 결과를 확인하는 작은 코드 실험실입니다.

## 기능

- JavaScript 코드 입력 및 실행
- `console.log`, `console.info`, `console.warn`, `console.error` 출력
- Hello World, 계산, 반복문, 배열/객체, 비동기 코드 예제
- 실행 중지 및 출력 지우기
- Ctrl + Enter 실행 단축키
- 실행 시간 제한(2.5초)

## 설치 방법 (Chrome / Edge)

1. 이 저장소에서 **Code → Download ZIP**을 선택하거나 저장소 ZIP을 내려받아 압축을 풉니다.
2. 압축을 푼 폴더에서 `script-lab-extension` 폴더를 찾습니다.
3. Chrome은 주소창에 `chrome://extensions`, Edge는 `edge://extensions`를 입력합니다.
4. **개발자 모드**를 켭니다.
5. **압축해제된 확장 프로그램을 로드**를 누르고 `script-lab-extension` 폴더를 선택합니다.
6. 브라우저의 확장 프로그램 메뉴에서 **Script Lab**을 열어 코드를 입력하고 실행합니다.

## 보안 설계와 제한

- 이 프로젝트는 Synapse/Oxygen 같은 Roblox 실행기나 게임 코드 주입기가 아닙니다.
- 다른 웹사이트, Roblox 클라이언트, 게임 메모리 또는 페이지 DOM에 코드를 주입하지 않습니다.
- `manifest.json`에는 사이트 접근 권한, 탭 권한, 콘텐츠 스크립트가 없습니다.
- 사용자 코드는 별도의 sandbox 페이지가 만든 전용 Web Worker에서 실행됩니다.
- Worker에는 DOM과 Chrome 확장 API가 없으며, CSP의 `connect-src 'none'`으로 네트워크 연결을 차단합니다.
- 실행 시간은 2.5초로 제한합니다.

따라서 브라우저 페이지를 변경하거나 Roblox 전용 API(예: `game`, `workspace`, `Players`)를 사용하는 스크립트는 실행되지 않습니다. 일반 JavaScript 문법과 계산, 문자열, 배열, 객체, 반복문, 비동기 코드 실험용입니다.

## 파일

- `manifest.json`: Manifest V3 설정
- `popup.html`, `popup.css`, `popup.js`: 확장 프로그램 UI와 메시지 처리
- `sandbox.html`, `sandbox.js`: 격리된 코드 실행기
