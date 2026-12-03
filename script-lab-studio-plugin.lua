--[[
  Script Lab for Roblox Studio
  A native Studio plugin for writing Luau and inserting it as a normal Script,
  LocalScript, or ModuleScript. It does not inject code into running games.
]]

assert(plugin, "Script Lab must be installed as a Roblox Studio plugin.")

local ChangeHistoryService = game:GetService("ChangeHistoryService")
local ScriptEditorService = game:GetService("ScriptEditorService")
local Selection = game:GetService("Selection")
local ServerScriptService = game:GetService("ServerScriptService")
local StarterPlayer = game:GetService("StarterPlayer")
local ReplicatedStorage = game:GetService("ReplicatedStorage")

local TOOLBAR_NAME = "Script Lab"
local WIDGET_ID = "ScriptLabLuauEditorWidget_v1"

local toolbar = plugin:CreateToolbar(TOOLBAR_NAME)
local openButton = toolbar:CreateButton(
	"OpenScriptLab",
	"Open Script Lab - Luau editor",
	"",
	"Script Lab"
)
openButton.ClickableWhenViewportHidden = true

local widgetInfo = DockWidgetPluginGuiInfo.new(
	Enum.InitialDockState.Right,
	false,
	false,
	620,
	600,
	420,
	360
)

local widget = plugin:CreateDockWidgetPluginGuiAsync(WIDGET_ID, widgetInfo)
widget.Title = "Script Lab · Luau Editor"

local COLORS = {
	background = Color3.fromRGB(15, 23, 39),
	panel = Color3.fromRGB(24, 36, 57),
	panel2 = Color3.fromRGB(31, 47, 72),
	border = Color3.fromRGB(55, 76, 105),
	text = Color3.fromRGB(238, 245, 255),
	muted = Color3.fromRGB(158, 177, 202),
	mint = Color3.fromRGB(119, 224, 196),
	blue = Color3.fromRGB(112, 166, 242),
	red = Color3.fromRGB(236, 116, 139),
}

local function make(className, properties, parent)
	local object = Instance.new(className)
	for property, value in pairs(properties) do
		object[property] = value
	end
	object.Parent = parent
	return object
end

local root = make("Frame", {
	Name = "Root",
	Size = UDim2.fromScale(1, 1),
	BackgroundColor3 = COLORS.background,
	BorderSizePixel = 0,
}, widget)

local padding = make("UIPadding", {
	PaddingTop = UDim.new(0, 14),
	PaddingBottom = UDim.new(0, 14),
	PaddingLeft = UDim.new(0, 14),
	PaddingRight = UDim.new(0, 14),
}, root)

local layout = make("UIListLayout", {
	FillDirection = Enum.FillDirection.Vertical,
	SortOrder = Enum.SortOrder.LayoutOrder,
	Padding = UDim.new(0, 10),
}, root)

local title = make("TextLabel", {
	Name = "Title",
	LayoutOrder = 1,
	Size = UDim2.new(1, 0, 0, 30),
	BackgroundTransparency = 1,
	Text = "⚡  SCRIPT LAB",
	TextColor3 = COLORS.text,
	TextSize = 20,
	Font = Enum.Font.GothamBold,
	TextXAlignment = Enum.TextXAlignment.Left,
}, root)

local subtitle = make("TextLabel", {
	Name = "Subtitle",
	LayoutOrder = 2,
	Size = UDim2.new(1, 0, 0, 22),
	BackgroundTransparency = 1,
	Text = "Roblox Studio Luau editor · 작성한 코드를 프로젝트에 Script로 추가합니다.",
	TextColor3 = COLORS.muted,
	TextSize = 11,
	Font = Enum.Font.Gotham,
	TextXAlignment = Enum.TextXAlignment.Left,
	TextWrapped = true,
}, root)

local targetRow = make("Frame", {
	Name = "TargetRow",
	LayoutOrder = 3,
	Size = UDim2.new(1, 0, 0, 38),
	BackgroundTransparency = 1,
}, root)

local targetLabel = make("TextLabel", {
	Size = UDim2.new(0.28, -5, 1, 0),
	BackgroundTransparency = 1,
	Text = "스크립트 유형",
	TextColor3 = COLORS.muted,
	TextSize = 12,
	Font = Enum.Font.GothamSemibold,
	TextXAlignment = Enum.TextXAlignment.Left,
}, targetRow)

local targetButton = make("TextButton", {
	Name = "TargetButton",
	Position = UDim2.new(0.28, 0, 0, 0),
	Size = UDim2.new(0.72, 0, 1, 0),
	BackgroundColor3 = COLORS.panel2,
	BorderSizePixel = 0,
	Text = "Script · ServerScriptService  ▾",
	TextColor3 = COLORS.text,
	TextSize = 12,
	Font = Enum.Font.GothamBold,
	AutoButtonColor = true,
}, targetRow)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, targetButton)
make("UIStroke", {Color = COLORS.border, Thickness = 1}, targetButton)

local nameRow = make("Frame", {
	Name = "NameRow",
	LayoutOrder = 4,
	Size = UDim2.new(1, 0, 0, 36),
	BackgroundTransparency = 1,
}, root)

make("TextLabel", {
	Size = UDim2.new(0.28, -5, 1, 0),
	BackgroundTransparency = 1,
	Text = "스크립트 이름",
	TextColor3 = COLORS.muted,
	TextSize = 12,
	Font = Enum.Font.GothamSemibold,
	TextXAlignment = Enum.TextXAlignment.Left,
}, nameRow)

local nameBox = make("TextBox", {
	Name = "ScriptName",
	Position = UDim2.new(0.28, 0, 0, 0),
	Size = UDim2.new(0.72, 0, 1, 0),
	BackgroundColor3 = COLORS.panel,
	BorderSizePixel = 0,
	Text = "MyScript",
	PlaceholderText = "예: MyScript",
	PlaceholderColor3 = COLORS.muted,
	TextColor3 = COLORS.text,
	TextSize = 13,
	Font = Enum.Font.Code,
	ClearTextOnFocus = false,
	TextXAlignment = Enum.TextXAlignment.Left,
}, nameRow)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, nameBox)
make("UIPadding", {
	PaddingLeft = UDim.new(0, 10),
	PaddingRight = UDim.new(0, 10),
}, nameBox)
make("UIStroke", {Color = COLORS.border, Thickness = 1}, nameBox)

local editorLabel = make("TextLabel", {
	Name = "EditorLabel",
	LayoutOrder = 5,
	Size = UDim2.new(1, 0, 0, 20),
	BackgroundTransparency = 1,
	Text = "Luau 코드",
	TextColor3 = COLORS.text,
	TextSize = 13,
	Font = Enum.Font.GothamBold,
	TextXAlignment = Enum.TextXAlignment.Left,
}, root)

local editor = make("TextBox", {
	Name = "CodeEditor",
	LayoutOrder = 6,
	Size = UDim2.new(1, 0, 1, -248),
	BackgroundColor3 = Color3.fromRGB(8, 15, 27),
	BorderSizePixel = 0,
	Text = [[-- Script Lab에서 작성한 Luau 코드
print("Hello from Roblox Studio!")

local part = Instance.new("Part")
part.Name = "ScriptLabPart"
part.Size = Vector3.new(4, 1, 4)
part.Position = Vector3.new(0, 5, 0)
part.Anchored = true
part.Parent = workspace
]],
	PlaceholderText = "-- 여기에 Luau 코드를 입력하세요.",
	PlaceholderColor3 = COLORS.muted,
	TextColor3 = Color3.fromRGB(213, 239, 229),
	TextSize = 13,
	Font = Enum.Font.Code,
	ClearTextOnFocus = false,
	MultiLine = true,
	TextWrapped = false,
	TextXAlignment = Enum.TextXAlignment.Left,
	TextYAlignment = Enum.TextYAlignment.Top,
}, root)
make("UICorner", {CornerRadius = UDim.new(0, 9)}, editor)
make("UIPadding", {
	PaddingTop = UDim.new(0, 10),
	PaddingBottom = UDim.new(0, 10),
	PaddingLeft = UDim.new(0, 10),
	PaddingRight = UDim.new(0, 10),
}, editor)
make("UIStroke", {Color = COLORS.border, Thickness = 1}, editor)

local exampleRow = make("Frame", {
	Name = "ExampleRow",
	LayoutOrder = 7,
	Size = UDim2.new(1, 0, 0, 34),
	BackgroundTransparency = 1,
}, root)

local exampleButton = make("TextButton", {
	Size = UDim2.new(0.5, -5, 1, 0),
	BackgroundColor3 = COLORS.panel2,
	BorderSizePixel = 0,
	Text = "예제 불러오기",
	TextColor3 = COLORS.text,
	TextSize = 12,
	Font = Enum.Font.GothamBold,
	AutoButtonColor = true,
}, exampleRow)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, exampleButton)

local clearButton = make("TextButton", {
	Position = UDim2.new(0.5, 5, 0, 0),
	Size = UDim2.new(0.5, -5, 1, 0),
	BackgroundColor3 = COLORS.panel2,
	BorderSizePixel = 0,
	Text = "코드 지우기",
	TextColor3 = COLORS.text,
	TextSize = 12,
	Font = Enum.Font.GothamBold,
	AutoButtonColor = true,
}, exampleRow)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, clearButton)

local insertButton = make("TextButton", {
	Name = "InsertScript",
	LayoutOrder = 8,
	Size = UDim2.new(1, 0, 0, 42),
	BackgroundColor3 = COLORS.mint,
	BorderSizePixel = 0,
	Text = "＋  프로젝트에 스크립트 추가",
	TextColor3 = Color3.fromRGB(7, 35, 28),
	TextSize = 14,
	Font = Enum.Font.GothamBold,
	AutoButtonColor = true,
}, root)
make("UICorner", {CornerRadius = UDim.new(0, 9)}, insertButton)

local status = make("TextLabel", {
	Name = "Status",
	LayoutOrder = 9,
	Size = UDim2.new(1, 0, 0, 34),
	BackgroundColor3 = COLORS.panel,
	BorderSizePixel = 0,
	Text = "준비 완료 · 코드를 작성하고 프로젝트에 추가하세요.",
	TextColor3 = COLORS.muted,
	TextSize = 11,
	Font = Enum.Font.Gotham,
	TextWrapped = true,
	TextXAlignment = Enum.TextXAlignment.Left,
}, root)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, status)
make("UIPadding", {
	PaddingLeft = UDim.new(0, 9),
	PaddingRight = UDim.new(0, 9),
}, status)

local notice = make("TextLabel", {
	Name = "SafetyNotice",
	LayoutOrder = 10,
	Size = UDim2.new(1, 0, 0, 40),
	BackgroundTransparency = 1,
	Text = "안내: 이 플러그인은 일반 Studio Script를 생성합니다. 실행은 Studio의 Play 테스트에서 확인하세요. loadstring이나 게임 외부 주입을 사용하지 않습니다.",
	TextColor3 = COLORS.muted,
	TextSize = 10,
	Font = Enum.Font.Gotham,
	TextWrapped = true,
	TextXAlignment = Enum.TextXAlignment.Left,
	TextYAlignment = Enum.TextYAlignment.Center,
}, root)

local targets = {
	{
		label = "Script · ServerScriptService",
		className = "Script",
		getParent = function()
			return ServerScriptService
		end,
		example = [[-- 서버에서 실행되는 Script
local Players = game:GetService("Players")

print("서버 스크립트가 시작되었습니다.")

Players.PlayerAdded:Connect(function(player)
	print(player.Name .. " 님이 게임에 참가했습니다.")
end)
]],
	},
	{
		label = "LocalScript · StarterPlayerScripts",
		className = "LocalScript",
		getParent = function()
			return StarterPlayer:WaitForChild("StarterPlayerScripts")
		end,
		example = [[-- 플레이어의 클라이언트에서 실행되는 LocalScript
local Players = game:GetService("Players")
local player = Players.LocalPlayer

print("안녕하세요, " .. player.Name .. " 님!")
]],
	},
	{
		label = "ModuleScript · ReplicatedStorage",
		className = "ModuleScript",
		getParent = function()
			return ReplicatedStorage
		end,
		example = [[-- 다른 Script 또는 LocalScript에서 require()로 사용하는 모듈
local ExampleModule = {}

function ExampleModule.Greet(name)
	return "안녕하세요, " .. name .. "!"
end

return ExampleModule
]],
	},
}

local targetIndex = 1
local function updateTargetLabel()
	targetButton.Text = targets[targetIndex].label .. "  ▾"
end

targetButton.MouseButton1Click:Connect(function()
	targetIndex += 1
	if targetIndex > #targets then
		targetIndex = 1
	end
	updateTargetLabel()
	status.Text = "대상 변경: " .. targets[targetIndex].label
end)

exampleButton.MouseButton1Click:Connect(function()
	editor.Text = targets[targetIndex].example
	status.Text = "선택한 유형에 맞는 예제를 불러왔습니다."
end)

clearButton.MouseButton1Click:Connect(function()
	editor.Text = ""
	status.Text = "코드를 지웠습니다."
end)

local function cleanName(rawName)
	local result = string.gsub(rawName, "[^%w_]", "")
	if result == "" then
		result = "ScriptLabScript"
	end
	if string.match(result, "^%d") then
		result = "Script_" .. result
	end
	return result
end

local function uniqueName(parent, baseName)
	local candidate = baseName
	local suffix = 2
	while parent:FindFirstChild(candidate) do
		candidate = baseName .. "_" .. tostring(suffix)
		suffix += 1
	end
	return candidate
end

local busy = false
insertButton.MouseButton1Click:Connect(function()
	if busy then
		return
	end

	local source = editor.Text
	if string.match(source, "^%s*$") then
		status.Text = "코드가 비어 있습니다. 먼저 Luau 코드를 입력하세요."
		status.TextColor3 = COLORS.red
		return
	end

	busy = true
	insertButton.Text = "스크립트 추가 중..."
	insertButton.Active = false
	insertButton.AutoButtonColor = false

	local target = targets[targetIndex]
	local parent = target.getParent()
	local scriptName = uniqueName(parent, cleanName(nameBox.Text))
	local newScript = Instance.new(target.className)
	newScript.Name = scriptName

	local recording = ChangeHistoryService:TryBeginRecording(
		"ScriptLab_InsertScript",
		"Script Lab: Insert " .. scriptName
	)

	if not recording then
		newScript:Destroy()
		status.Text = "Studio 변경 기록을 시작할 수 없습니다. Play 테스트 중인지 확인하세요."
		status.TextColor3 = COLORS.red
		busy = false
		insertButton.Text = "＋  프로젝트에 스크립트 추가"
		insertButton.Active = true
		insertButton.AutoButtonColor = true
		return
	end

	local success, err = pcall(function()
		newScript.Parent = parent
		ScriptEditorService:UpdateSourceAsync(newScript, function()
			return source
		end)
	end)

	if success then
		ChangeHistoryService:FinishRecording(recording, Enum.FinishRecordingOperation.Commit)
		Selection:Set({newScript})
		status.Text = scriptName .. " 생성 완료 · " .. parent:GetFullName()
		status.TextColor3 = COLORS.mint
	else
		pcall(function()
			newScript:Destroy()
			ChangeHistoryService:FinishRecording(recording, Enum.FinishRecordingOperation.Cancel)
		end)
		status.Text = "생성 실패: " .. tostring(err)
		status.TextColor3 = COLORS.red
	end

	busy = false
	insertButton.Text = "＋  프로젝트에 스크립트 추가"
	insertButton.Active = true
	insertButton.AutoButtonColor = true
end)

openButton.Click:Connect(function()
	widget.Enabled = not widget.Enabled
	openButton:SetActive(widget.Enabled)
end)

widget:GetPropertyChangedSignal("Enabled"):Connect(function()
	openButton:SetActive(widget.Enabled)
end)

widget:BindToClose(function()
	openButton:SetActive(false)
end)

updateTargetLabel()
