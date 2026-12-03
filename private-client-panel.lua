--[[
    Private Client Panel
    Put this LocalScript in StarterPlayer > StarterPlayerScripts.
    Local-only visual customization for an experience you own/manage.
    No remote calls, no game-state changes, no other-player targeting.
]]

local Players = game:GetService("Players")
local UserInputService = game:GetService("UserInputService")
local Lighting = game:GetService("Lighting")
local Workspace = game:GetService("Workspace")

local player = Players.LocalPlayer

-- For a group-owned experience, add your Roblox UserId here.
-- Example: local ALLOWED_USER_IDS = {123456789}
local ALLOWED_USER_IDS = {}

local isUserCreator = game.CreatorType == Enum.CreatorType.User and player.UserId == game.CreatorId
local isAllowedUser = table.find(ALLOWED_USER_IDS, player.UserId) ~= nil

if not (isUserCreator or isAllowedUser) then
    return
end

local GUI_NAME = "PrivateClientPanel"
local EFFECT_NAME = "PrivateClientColorEffect"
local HIGHLIGHT_NAME = "PrivateClientSelfAura"

local previousGui = player:WaitForChild("PlayerGui"):FindFirstChild(GUI_NAME)
if previousGui then
    previousGui:Destroy()
end

local originalFov = 70
local currentCamera = Workspace.CurrentCamera
if currentCamera then
    originalFov = currentCamera.FieldOfView
end

-- Settings exported from Private Client Companion can be pasted here.
local DEFAULT_CONFIG = {
    aura = false,
    crosshair = false,
    fov = 70,
    themeIndex = 1, -- 1=기본, 2=선명, 3=따뜻함, 4=차가움
}

local state = {
    aura = DEFAULT_CONFIG.aura == true,
    crosshair = DEFAULT_CONFIG.crosshair == true,
    themeIndex = math.clamp(tonumber(DEFAULT_CONFIG.themeIndex) or 1, 1, 4),
    fov = math.clamp(tonumber(DEFAULT_CONFIG.fov) or originalFov, 60, 100),
}

local themes = {
    {
        name = "기본",
        tint = Color3.fromRGB(255, 255, 255),
        saturation = 0,
        contrast = 0,
        brightness = 0,
    },
    {
        name = "선명",
        tint = Color3.fromRGB(235, 250, 255),
        saturation = 0.18,
        contrast = 0.08,
        brightness = 0,
    },
    {
        name = "따뜻함",
        tint = Color3.fromRGB(255, 235, 215),
        saturation = 0.08,
        contrast = 0.03,
        brightness = 0.01,
    },
    {
        name = "차가움",
        tint = Color3.fromRGB(215, 235, 255),
        saturation = 0.04,
        contrast = 0.06,
        brightness = 0,
    },
}

local existingEffect = Lighting:FindFirstChild(EFFECT_NAME)
if existingEffect then
    existingEffect:Destroy()
end

local colorEffect = Instance.new("ColorCorrectionEffect")
colorEffect.Name = EFFECT_NAME
colorEffect.Enabled = true
colorEffect.Parent = Lighting

local function make(className, props, parent)
    local object = Instance.new(className)
    for key, value in pairs(props) do
        object[key] = value
    end
    object.Parent = parent
    return object
end

local screenGui = make("ScreenGui", {
    Name = GUI_NAME,
    ResetOnSpawn = false,
    IgnoreGuiInset = true,
    DisplayOrder = 50,
    ZIndexBehavior = Enum.ZIndexBehavior.Sibling,
}, player:WaitForChild("PlayerGui"))

local crosshairGui = make("ScreenGui", {
    Name = "PrivateClientCrosshair",
    ResetOnSpawn = false,
    IgnoreGuiInset = true,
    DisplayOrder = 49,
}, player.PlayerGui)

local crosshair = make("Frame", {
    Name = "Dot",
    AnchorPoint = Vector2.new(0.5, 0.5),
    Position = UDim2.fromScale(0.5, 0.5),
    Size = UDim2.fromOffset(7, 7),
    BackgroundColor3 = Color3.fromRGB(255, 255, 255),
    BackgroundTransparency = 0.05,
    BorderSizePixel = 0,
    Visible = false,
}, crosshairGui)

make("UICorner", {
    CornerRadius = UDim.new(1, 0),
}, crosshair)

make("UIStroke", {
    Color = Color3.fromRGB(20, 25, 35),
    Thickness = 1,
}, crosshair)

local panel = make("Frame", {
    Name = "Panel",
    AnchorPoint = Vector2.new(0.5, 0.5),
    Position = UDim2.fromScale(0.5, 0.5),
    Size = UDim2.fromOffset(340, 490),
    BackgroundColor3 = Color3.fromRGB(17, 26, 43),
    BorderSizePixel = 0,
}, screenGui)

make("UICorner", {CornerRadius = UDim.new(0, 14)}, panel)
make("UIStroke", {Color = Color3.fromRGB(66, 91, 119), Thickness = 1}, panel)

local topBar = make("Frame", {
    Name = "TopBar",
    Size = UDim2.new(1, 0, 0, 66),
    BackgroundColor3 = Color3.fromRGB(27, 42, 65),
    BorderSizePixel = 0,
}, panel)
make("UICorner", {CornerRadius = UDim.new(0, 14)}, topBar)

make("Frame", {
    Position = UDim2.new(0, 0, 1, -14),
    Size = UDim2.new(1, 0, 0, 14),
    BackgroundColor3 = topBar.BackgroundColor3,
    BorderSizePixel = 0,
}, topBar)

make("TextLabel", {
    Position = UDim2.fromOffset(15, 10),
    Size = UDim2.new(1, -65, 0, 25),
    BackgroundTransparency = 1,
    Text = "⚡ PRIVATE CLIENT",
    TextColor3 = Color3.fromRGB(232, 245, 255),
    TextSize = 17,
    Font = Enum.Font.GothamBold,
    TextXAlignment = Enum.TextXAlignment.Left,
}, topBar)

make("TextLabel", {
    Position = UDim2.fromOffset(16, 36),
    Size = UDim2.new(1, -75, 0, 18),
    BackgroundTransparency = 1,
    Text = "PERSONAL VISUAL SETTINGS  ·  RIGHT SHIFT",
    TextColor3 = Color3.fromRGB(159, 181, 204),
    TextSize = 9,
    Font = Enum.Font.GothamMedium,
    TextXAlignment = Enum.TextXAlignment.Left,
}, topBar)

local closeButton = make("TextButton", {
    Position = UDim2.new(1, -43, 0, 13),
    Size = UDim2.fromOffset(29, 29),
    BackgroundColor3 = Color3.fromRGB(66, 78, 101),
    BorderSizePixel = 0,
    Text = "×",
    TextColor3 = Color3.fromRGB(255, 255, 255),
    TextSize = 20,
    Font = Enum.Font.GothamBold,
    AutoButtonColor = true,
}, topBar)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, closeButton)

local body = make("Frame", {
    Position = UDim2.fromOffset(14, 78),
    Size = UDim2.new(1, -28, 1, -92),
    BackgroundTransparency = 1,
}, panel)

make("UIListLayout", {
    FillDirection = Enum.FillDirection.Vertical,
    SortOrder = Enum.SortOrder.LayoutOrder,
    Padding = UDim.new(0, 9),
}, body)

local function addSection(text, order)
    return make("TextLabel", {
        LayoutOrder = order,
        Size = UDim2.new(1, 0, 0, 18),
        BackgroundTransparency = 1,
        Text = text,
        TextColor3 = Color3.fromRGB(139, 190, 184),
        TextSize = 10,
        Font = Enum.Font.GothamBold,
        TextXAlignment = Enum.TextXAlignment.Left,
    }, body)
end

local function addRow(order)
    return make("Frame", {
        LayoutOrder = order,
        Size = UDim2.new(1, 0, 0, 43),
        BackgroundColor3 = Color3.fromRGB(28, 42, 64),
        BorderSizePixel = 0,
    }, body)
end

local function addLabel(parent, text)
    return make("TextLabel", {
        Position = UDim2.fromOffset(11, 0),
        Size = UDim2.new(0.55, -10, 1, 0),
        BackgroundTransparency = 1,
        Text = text,
        TextColor3 = Color3.fromRGB(230, 238, 249),
        TextSize = 12,
        Font = Enum.Font.GothamSemibold,
        TextXAlignment = Enum.TextXAlignment.Left,
    }, parent)
end

local function addButton(parent, text, position, size)
    local button = make("TextButton", {
        Position = position,
        Size = size,
        BackgroundColor3 = Color3.fromRGB(48, 68, 91),
        BorderSizePixel = 0,
        Text = text,
        TextColor3 = Color3.fromRGB(242, 248, 255),
        TextSize = 11,
        Font = Enum.Font.GothamBold,
        AutoButtonColor = true,
    }, parent)
    make("UICorner", {CornerRadius = UDim.new(0, 8)}, button)
    return button
end

local function applyFov()
    local camera = Workspace.CurrentCamera
    if camera then
        camera.FieldOfView = state.fov
    end
end

Workspace:GetPropertyChangedSignal("CurrentCamera"):Connect(function()
    task.defer(applyFov)
end)

addSection("PERSONAL CHARACTER EFFECTS", 1)

local auraRow = addRow(2)
addLabel(auraRow, "내 캐릭터 오라")
local auraButton = addButton(auraRow, "OFF", UDim2.new(1, -79, 0.5, -13), UDim2.fromOffset(67, 26))

local crosshairRow = addRow(3)
addLabel(crosshairRow, "중앙 조준점")
local crosshairButton = addButton(crosshairRow, "OFF", UDim2.new(1, -79, 0.5, -13), UDim2.fromOffset(67, 26))

addSection("CAMERA", 4)

local fovRow = addRow(5)
addLabel(fovRow, "카메라 시야각")
local fovValue = make("TextLabel", {
    Position = UDim2.new(0.59, 0, 0, 0),
    Size = UDim2.fromOffset(44, 43),
    BackgroundTransparency = 1,
    Text = tostring(state.fov) .. "°",
    TextColor3 = Color3.fromRGB(195, 242, 226),
    TextSize = 12,
    Font = Enum.Font.GothamBold,
}, fovRow)
local fovMinus = addButton(fovRow, "−", UDim2.new(1, -87, 0.5, -13), UDim2.fromOffset(31, 26))
local fovPlus = addButton(fovRow, "+", UDim2.new(1, -47, 0.5, -13), UDim2.fromOffset(31, 26))

local fovHint = make("TextLabel", {
    LayoutOrder = 6,
    Size = UDim2.new(1, 0, 0, 15),
    BackgroundTransparency = 1,
    Text = "60°–100° · 내 화면 카메라에만 적용",
    TextColor3 = Color3.fromRGB(151, 169, 192),
    TextSize = 9,
    Font = Enum.Font.Gotham,
    TextXAlignment = Enum.TextXAlignment.Left,
}, body)

addSection("SCREEN COLOR", 7)

local themeRow = addRow(8)
addLabel(themeRow, "화면 색감")
local themeButton = addButton(themeRow, "기본", UDim2.new(1, -106, 0.5, -13), UDim2.fromOffset(94, 26))

local resetButton = make("TextButton", {
    LayoutOrder = 9,
    Size = UDim2.new(1, 0, 0, 38),
    BackgroundColor3 = Color3.fromRGB(55, 65, 86),
    BorderSizePixel = 0,
    Text = "↺  모든 설정 초기화",
    TextColor3 = Color3.fromRGB(241, 245, 252),
    TextSize = 12,
    Font = Enum.Font.GothamBold,
    AutoButtonColor = true,
}, body)
make("UICorner", {CornerRadius = UDim.new(0, 8)}, resetButton)

local footer = make("TextLabel", {
    LayoutOrder = 10,
    Size = UDim2.new(1, 0, 0, 22),
    BackgroundTransparency = 1,
    Text = "LOCAL ONLY  ·  다른 플레이어에게 설정이 전송되지 않습니다.",
    TextColor3 = Color3.fromRGB(124, 158, 167),
    TextSize = 9,
    Font = Enum.Font.GothamMedium,
    TextWrapped = true,
}, body)

local currentHighlight

local function updateAuraButton()
    auraButton.Text = state.aura and "ON" or "OFF"
    auraButton.BackgroundColor3 = state.aura
        and Color3.fromRGB(35, 112, 91)
        or Color3.fromRGB(48, 68, 91)
end

local function updateCrosshairButton()
    crosshairButton.Text = state.crosshair and "ON" or "OFF"
    crosshairButton.BackgroundColor3 = state.crosshair
        and Color3.fromRGB(35, 112, 91)
        or Color3.fromRGB(48, 68, 91)
    crosshair.Visible = state.crosshair
end

local function applyAura(character)
    if currentHighlight then
        currentHighlight:Destroy()
        currentHighlight = nil
    end

    if not state.aura or not character then
        return
    end

    local highlight = Instance.new("Highlight")
    highlight.Name = HIGHLIGHT_NAME
    highlight.Adornee = character
    highlight.FillColor = Color3.fromRGB(74, 229, 190)
    highlight.OutlineColor = Color3.fromRGB(217, 255, 244)
    highlight.FillTransparency = 0.86
    highlight.OutlineTransparency = 0.08
    highlight.DepthMode = Enum.HighlightDepthMode.Occluded
    highlight.Parent = character
    currentHighlight = highlight
end

local function updateTheme()
    local theme = themes[state.themeIndex]
    colorEffect.TintColor = theme.tint
    colorEffect.Saturation = theme.saturation
    colorEffect.Contrast = theme.contrast
    colorEffect.Brightness = theme.brightness
    themeButton.Text = theme.name
end

auraButton.MouseButton1Click:Connect(function()
    state.aura = not state.aura
    applyAura(player.Character)
    updateAuraButton()
end)

crosshairButton.MouseButton1Click:Connect(function()
    state.crosshair = not state.crosshair
    updateCrosshairButton()
end)

fovMinus.MouseButton1Click:Connect(function()
    state.fov = math.clamp(state.fov - 5, 60, 100)
    fovValue.Text = tostring(state.fov) .. "°"
    applyFov()
end)

fovPlus.MouseButton1Click:Connect(function()
    state.fov = math.clamp(state.fov + 5, 60, 100)
    fovValue.Text = tostring(state.fov) .. "°"
    applyFov()
end)

themeButton.MouseButton1Click:Connect(function()
    state.themeIndex += 1
    if state.themeIndex > #themes then
        state.themeIndex = 1
    end
    updateTheme()
end)

local function resetSettings()
    state.aura = false
    state.crosshair = false
    state.themeIndex = 1
    state.fov = originalFov

    applyAura(player.Character)
    applyFov()
    updateAuraButton()
    updateCrosshairButton()
    updateTheme()
    fovValue.Text = tostring(state.fov) .. "°"
end

resetButton.MouseButton1Click:Connect(resetSettings)

player.CharacterAdded:Connect(function(character)
    task.wait(0.25)
    applyAura(character)
end)

closeButton.MouseButton1Click:Connect(function()
    panel.Visible = false
end)

UserInputService.InputBegan:Connect(function(input, processed)
    if processed then
        return
    end

    if input.KeyCode == Enum.KeyCode.RightShift then
        panel.Visible = not panel.Visible
    end
end)

local isDragging = false
local dragStart
local startPosition

topBar.InputBegan:Connect(function(input)
    if input.UserInputType == Enum.UserInputType.MouseButton1
        or input.UserInputType == Enum.UserInputType.Touch then
        isDragging = true
        dragStart = input.Position
        startPosition = panel.Position
    end
end)

UserInputService.InputChanged:Connect(function(input)
    if not isDragging then
        return
    end

    if input.UserInputType == Enum.UserInputType.MouseMovement
        or input.UserInputType == Enum.UserInputType.Touch then
        local delta = input.Position - dragStart
        panel.Position = UDim2.new(
            startPosition.X.Scale,
            startPosition.X.Offset + delta.X,
            startPosition.Y.Scale,
            startPosition.Y.Offset + delta.Y
        )
    end
end)

UserInputService.InputEnded:Connect(function(input)
    if input.UserInputType == Enum.UserInputType.MouseButton1
        or input.UserInputType == Enum.UserInputType.Touch then
        isDragging = false
    end
end)

updateAuraButton()
updateCrosshairButton()
updateTheme()
applyFov()
