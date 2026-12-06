#include <QGuiApplication>
#include <QQmlApplicationEngine>
#include <QQmlContext>
#include <QProcess>
#include <QStandardPaths>
#include <QUrl>
#include <QFileInfo>
#include <QStorageInfo>
#include <QDir>
#include <QVariantMap>

class SystemBridge : public QObject {
    Q_OBJECT
public:
    Q_INVOKABLE bool launch(const QString &app) {
        const QStringList allowed={"firefox-esr","dolphin","konsole","kate","systemsettings","partitionmanager"};
        if (!allowed.contains(app)) return false;
        return QProcess::startDetached(app, {});
    }
    Q_INVOKABLE bool openExe(const QUrl &url) {
        if (!url.isLocalFile()) return false;
        const QFileInfo file(url.toLocalFile());
        if (!file.isFile() || file.suffix().compare("exe",Qt::CaseInsensitive)!=0) return false;
        return QProcess::startDetached("flow-win", {file.absoluteFilePath()});
    }
    Q_INVOKABLE bool system32() { return QProcess::startDetached("flow-win", {"--system32"}); }
    Q_INVOKABLE QVariantList volumes() {
        QVariantList out;
        for (const auto &v : QStorageInfo::mountedVolumes()) {
            if (!v.isValid() || !v.isReady() || v.bytesTotal()<=0) continue;
            const auto type=QString::fromLatin1(v.fileSystemType());
            if (QStringList{"tmpfs","devtmpfs","squashfs","proc","sysfs","cgroup2"}.contains(type)) continue;
            out.append(QVariantMap{{"name",v.displayName()},{"path",v.rootPath()},{"type",type},{"total",double(v.bytesTotal())},{"free",double(v.bytesAvailable())}});
        }
        return out;
    }
    Q_INVOKABLE QString user() {return qEnvironmentVariable("USER","flow");}
};
int main(int argc,char **argv) {
    QGuiApplication app(argc,argv);
    app.setApplicationName("Flow Center");
    app.setOrganizationName("FlowOS");
    SystemBridge bridge;
    QQmlApplicationEngine engine;
    engine.rootContext()->setContextProperty("systemBridge",&bridge);
    QObject::connect(&engine,&QQmlApplicationEngine::objectCreationFailed,&app,[](){QCoreApplication::exit(1);},Qt::QueuedConnection);
    engine.load(QUrl("qrc:/flow/ui/Main.qml"));
    return app.exec();
}
#include "main.moc"
