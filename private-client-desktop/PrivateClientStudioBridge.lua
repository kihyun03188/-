-- Private Client Studio Bridge
-- Local Roblox Studio plugin. Read-only telemetry is sent to the desktop app over localhost.
-- It does not modify the place or read chat, credentials, or player usernames.

local HttpService = game:GetService("HttpService")
local RunService = game:GetService("RunService")
local Players = game:GetService("Players")
local Selection = game:GetService("Selection")

local ENDPOINT = "ws://127.0.0.1:43172/studio"
local UPDATE_INTERVAL = 1.5

local toolbar = plugin:CreateToolbar("Private Client")
local openButton = toolbar:CreateButton("PrivateClientBridge", "Open Private Client desktop bridge", "rbxassetid://4458901886")
openButton.ClickableWhenViewportHidden = true

local widgetInfo = DockWidgetPluginGuiInfo.new(
    Enum.InitialDockWidgetPluginGuiInfo.Right, false, false, 360, 260, 320, 220
)
local widget = plugin:CreateDockWidgetPluginGui("PrivateClientStudioBridge", widgetInfo)
widget.Title = "Private Client Studio Bridge"

local root = Instance.new("Frame")
root.Size = UDim2.fromScale(1, 1)
root.BackgroundColor3 = Color3.fromRGB(24, 32, 47)
root.BorderSizePixel = 0
root.Parent = widget

local padding = Instance.new("UIPadding")
padding.PaddingTop = UDim.new(0, 12)
padding.PaddingBottom = UDim.new(0, 12)
padding.PaddingLeft = UDim.new(0, 12)
padding.PaddingRight = UDim.new(0, 12)
padding.Parent = root

local layout = Instance.new("UIListLayout")
layout.Padding = UDim.new(0, 8)
layout.SortOrder = Enum.SortOrder.LayoutOrder
layout.Parent = root

local function makeLabel(text, height, order)
    local label = Instance.new("TextLabel")
    label.LayoutOrder = order
    label.Size = UDim2.new(1, 0, 0, height)
    label.BackgroundTransparency = 1
    label.TextColor3 = Color3.fromRGB(228, 238, 250)
    label.TextXAlignment = Enum.TextXAlignment.Left
    label.Font = Enum.Font.Gotham
    label.TextSize = 12
    label.TextWrapped = true
    label.Text = text
    label.Parent = root
    return label
end

local heading = makeLabel("Connect this Studio session to your desktop companion.", 34, 1)
heading.Font = Enum.Font.GothamBold
heading.TextSize = 13

local tokenBox = Instance.new("TextBox")
tokenBox.LayoutOrder = 2
tokenBox.Size = UDim2.new(1, 0, 0, 32)
tokenBox.BackgroundColor3 = Color3.fromRGB(12, 19, 31)
tokenBox.TextColor3 = Color3.fromRGB(235, 243, 255)
tokenBox.PlaceholderText = "Paste the session token from the desktop app"
tokenBox.ClearTextOnFocus = false
tokenBox.Font = Enum.Font.Code
tokenBox.TextSize = 11
tokenBox.Text = ""
tokenBox.Parent = root

local connectButton = Instance.new("TextButton")
connectButton.LayoutOrder = 3
connectButton.Size = UDim2.new(1, 0, 0, 34)
connectButton.BackgroundColor3 = Color3.fromRGB(38, 126, 96)
connectButton.TextColor3 = Color3.fromRGB(255, 255, 255)
connectButton.Font = Enum.Font.GothamBold
connectButton.TextSize = 12
connectButton.Text = "Connect"
connectButton.Parent = root

local statusLabel = makeLabel("Status: disconnected", 30, 4)
local detailsLabel = makeLabel("No data sent yet.", 55, 5)
detailsLabel.TextColor3 = Color3.fromRGB(173, 190, 211)

local socket
local authenticated = false
local running = true
local selectionConnection

local function setStatus(text)
    statusLabel.Text = "Status: " .. text
end

local function getSelectionSummary()
    local result = {}
    local ok, selected = pcall(function()
        return Selection:Get()
    end)
    if not ok then return result end
    for _, object in ipairs(selected) do
        if #result >= 10 then break end
        table.insert(result, string.sub(object.Name .. " (" .. object.ClassName .. ")", 1, 70))
    end
    return result
end

local function collectTelemetry()
    local playerCount = 0
    pcall(function() playerCount = #Players:GetPlayers() end)
    local workspaceCount = 0
    pcall(function() workspaceCount = #workspace:GetChildren() end)
    return {
        kind = "telemetry",
        placeId = game.PlaceId,
        gameId = game.GameId,
        isRunning = RunService:IsRunning(),
        playerCount = playerCount,
        workspaceChildCount = workspaceCount,
        selection = getSelectionSummary(),
        sentAt = os.time(),
    }
end

local function sendTelemetry()
    if not socket or not authenticated then return end
    local ok, err = pcall(function()
        socket:Send(HttpService:JSONEncode(collectTelemetry()))
    end)
    if not ok then setStatus("send failed: " .. tostring(err)) end
end

local function disconnect()
    authenticated = false
    local oldSocket = socket
    socket = nil
    if oldSocket then pcall(function() oldSocket:Close() end) end
    setStatus("disconnected")
end

local function connect()
    disconnect()
    local token = tokenBox.Text
    if token == nil or token == "" then
        setStatus("paste the desktop session token first")
        return
    end
    setStatus("connecting to localhost…")

    local ok, result = pcall(function()
        return HttpService:CreateWebStreamClient(
            Enum.WebStreamClientType.WebSocket,
            { Url = ENDPOINT }
        )
    end)
    if not ok then
        setStatus("connection error: " .. tostring(result))
        return
    end

    socket = result
    result.Opened:Connect(function()
        if socket ~= result then return end
        result:Send(HttpService:JSONEncode({ kind = "auth", token = token }))
        setStatus("socket opened; checking token…")
    end)

    result.MessageReceived:Connect(function(message)
        if socket ~= result then return end
        local decodedOk, data = pcall(function() return HttpService:JSONDecode(message) end)
        if decodedOk and type(data) == "table" and data.kind == "auth_ok" then
            authenticated = true
            setStatus("connected · live telemetry active")
            sendTelemetry()
        end
    end)

    result.Error:Connect(function(code, message)
        if socket == result then
            authenticated = false
            setStatus("error " .. tostring(code) .. ": " .. tostring(message))
        end
    end)

    result.Closed:Connect(function()
        if socket == result then
            authenticated = false
            setStatus("connection closed")
        end
    end)
end

connectButton.Activated:Connect(connect)
openButton.Click:Connect(function() widget.Enabled = not widget.Enabled end)

selectionConnection = Selection.SelectionChanged:Connect(function()
    if authenticated then sendTelemetry() end
end)

task.spawn(function()
    while running do
        if authenticated then
            local data = collectTelemetry()
            detailsLabel.Text = string.format(
                "Place ID: %s   ·   Play test: %s\nPlayers: %d   ·   Workspace objects: %d\nSelected: %d",
                tostring(data.placeId),
                data.isRunning and "yes" or "no",
                data.playerCount,
                data.workspaceChildCount,
                #data.selection
            )
            sendTelemetry()
        end
        task.wait(UPDATE_INTERVAL)
    end
end)

plugin.Unloading:Connect(function()
    running = false
    if selectionConnection then selectionConnection:Disconnect() end
    disconnect()
end)

setStatus("disconnected · paste token and connect")
