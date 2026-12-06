import QtQuick
import QtQuick.Controls
import QtQuick.Layouts
import QtQuick.Dialogs

ApplicationWindow {
    id: win
    visible: true
    width: 1080
    height: 700
    minimumWidth: 800
    minimumHeight: 580
    title: "Flow Center"
    color: "#0a1220"
    property string message: ""
    property var disks: systemBridge.volumes()
    property real phase: 0
    NumberAnimation on phase { from: 0; to: 6.28318; duration: 14000; loops: Animation.Infinite; running: true }
    Item {
        id: scene
        anchors.fill: parent
        Rectangle {
            anchors.fill: parent
            gradient: Gradient {
                GradientStop { position: 0; color: "#172b50" }
                GradientStop { position: 1; color: "#111322" }
            }
        }
        Repeater {
            model: 5
            Rectangle {
                id: orb
                required property int index
                width: scene.width*.49
                height: width
                radius: width/2
                x: scene.width*(.18+index*.14)-width/2+Math.sin(win.phase+index)*70
                y: scene.height*.46-height/2+Math.cos(win.phase+index*1.7)*140
                color: ["#3c5bad","#6954ae","#327a9b","#74c7b9","#554b83"][index]
                opacity: .7
                rotation: 15
                gradient: Gradient {
                    GradientStop { position: 0; color: Qt.lighter(orb.color,1.2) }
                    GradientStop { position: 1; color: Qt.rgba(.04,.08,.15,.12) }
                }
            }
        }
    }
    ColumnLayout {
        anchors.fill: parent
        anchors.margins: 36
        spacing: 16
        RowLayout {
            Layout.fillWidth: true
            ColumnLayout {
                Label { text: "F L O W  /  S Y S T E M"; color: "#b5e4e5"; font.pixelSize: 12; font.letterSpacing: 2 }
                Label { text: "Your workspace."; color: "white"; font.pixelSize: 42; font.weight: Font.Light }
            }
            Item { Layout.fillWidth: true }
            Label { text: "@" + systemBridge.user(); color: "#dbeaff"; font.pixelSize: 16 }
        }
        RowLayout {
            Layout.fillWidth: true
            Layout.fillHeight: true
            spacing: 16
            GlassPanel {
                backdrop: scene
                Layout.fillWidth: true
                Layout.fillHeight: true
                content: ColumnLayout {
                    anchors.fill: parent
                    spacing: 12
                    Label { text: "Applications"; color: "white"; font.pixelSize: 25 }
                    Label { text: "Launch native apps or trusted Windows executables."; color: "#d5e2f4"; wrapMode: Text.WordWrap; Layout.fillWidth: true }
                    GridLayout {
                        Layout.fillWidth: true
                        columns: 2
                        columnSpacing: 10
                        rowSpacing: 10
                        Repeater {
                            model: [{name:"Firefox",cmd:"firefox-esr"},{name:"Files",cmd:"dolphin"},{name:"Terminal",cmd:"konsole"},{name:"Editor",cmd:"kate"},{name:"Settings",cmd:"systemsettings"},{name:"Disks",cmd:"partitionmanager"}]
                            Button {
                                required property var modelData
                                text: modelData.name
                                Layout.fillWidth: true
                                Layout.preferredHeight: 50
                                onClicked: if (!systemBridge.launch(modelData.cmd)) win.message="Could not open "+modelData.name
                                background: Rectangle { radius: 13; color: parent.down ? "#5bffffff" : parent.hovered ? "#38ffffff" : "#20ffffff"; border.color: "#42ffffff" }
                                contentItem: Label { text: parent.text; color: "white"; horizontalAlignment: Text.AlignHCenter; verticalAlignment: Text.AlignVCenter }
                            }
                        }
                    }
                    Button { text: "Choose Windows EXE…"; Layout.fillWidth: true; onClicked: exe.open() }
                    Button { text: "Open Wine System32"; Layout.fillWidth: true; onClicked: if (!systemBridge.system32()) win.message="Wine could not be started." }
                    Item { Layout.fillHeight: true }
                }
            }
            GlassPanel {
                backdrop: scene
                Layout.preferredWidth: 330
                Layout.fillHeight: true
                content: ColumnLayout {
                    anchors.fill: parent
                    spacing: 12
                    Label { text: "Storage"; color: "white"; font.pixelSize: 25 }
                    Button { text: "Refresh volumes"; onClicked: win.disks=systemBridge.volumes() }
                    ListView {
                        Layout.fillWidth: true
                        Layout.fillHeight: true
                        clip: true
                        spacing: 12
                        model: win.disks
                        delegate: Column {
                            required property var modelData
                            width: ListView.view.width
                            spacing: 6
                            Label { text: modelData.path+"  ·  "+modelData.type; width: parent.width; elide: Text.ElideRight; color:"white" }
                            ProgressBar { width: parent.width; from: 0; to: 1; value: Math.min(1,Math.max(0,1-modelData.free/modelData.total)) }
                            Label { text: (modelData.free/1073741824).toFixed(1)+" GiB free"; color:"#d6e1f5" }
                        }
                    }
                }
            }
        }
        Label { text: win.message || "FlowGlass 0.1 · GPU scene sampling  /  FlowOS developer preview"; color: "#e5efff"; Layout.fillWidth:true; elide: Text.ElideRight }
    }
    FileDialog {
        id: exe
        title: "Choose a trusted Windows application"
        nameFilters: ["Windows executable (*.exe *.EXE)"]
        onAccepted: confirm.open()
    }
    Dialog {
        id: confirm
        title: "Run Windows application?"
        modal: true
        anchors.centerIn: parent
        standardButtons: Dialog.Ok | Dialog.Cancel
        Label { text: "Only run executables you trust. Wine is not a security sandbox."; wrapMode: Text.WordWrap; width: 320 }
        onAccepted: if (!systemBridge.openExe(exe.selectedFile)) win.message="Unable to start Windows application."
    }
}
