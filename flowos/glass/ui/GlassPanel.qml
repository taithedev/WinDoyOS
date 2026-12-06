import QtQuick
Item {
    id: panel
    required property Item backdrop
    property real cornerRadius: 30
    property real refraction: 23
    property real blurRadius: 4
    property alias content: inner.data
    ShaderEffectSource {
        id: capture
        sourceItem: panel.backdrop
        live: true
        hideSource: false
        visible: false
    }
    ShaderEffect {
        anchors.fill: parent
        property variant source: capture
        property vector2d sourceSize: Qt.vector2d(panel.backdrop.width,panel.backdrop.height)
        property vector2d panelOrigin: { let p=panel.mapToItem(panel.backdrop,0,0); return Qt.vector2d(p.x,p.y) }
        property vector2d panelSize: Qt.vector2d(width,height)
        property real radius: panel.cornerRadius
        property real strength: panel.refraction
        property real frost: panel.blurRadius
        fragmentShader: "qrc:/flow/shaders/glass.frag.qsb"
    }
    Item { id: inner; anchors.fill: parent; anchors.margins: 24 }
}
