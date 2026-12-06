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
#include <QNetworkAccessManager>
#include <QNetworkRequest>
#include <QNetworkReply>
#include <QJsonDocument>
#include <QJsonObject>
#include <QTimer>
#include <QSettings>

class AccountBridge : public QObject {
    Q_OBJECT
    Q_PROPERTY(QString username READ username NOTIFY changed)
    Q_PROPERTY(QString status READ status NOTIFY changed)
    Q_PROPERTY(bool busy READ busy NOTIFY changed)
    Q_PROPERTY(QString theme READ theme NOTIFY changed)
    QNetworkAccessManager net;
    QString name, token, info="Cloud account optional. Local login stays independent.", appearance;
    bool loading=false;
public:
    QString username() const {return name;}
    QString status() const {return info;}
    QString theme() const {return appearance;}
    bool busy() const {return loading;}
    Q_INVOKABLE void request(const QString &action,const QString &user="",const QString &password="",const QString &theme="") {
        if(loading) return;
        if(!QStringList{"register","login","logout","me","preferences"}.contains(action)) return;
        if((action=="register"||action=="login")&&!token.isEmpty()) return;
        QNetworkRequest req(QUrl("https://windoyos-auth.vercel.app/api/account"));
        req.setHeader(QNetworkRequest::ContentTypeHeader,"application/json");
        req.setTransferTimeout(20000);
        req.setAttribute(QNetworkRequest::RedirectPolicyAttribute,QNetworkRequest::ManualRedirectPolicy);
        if(!token.isEmpty())req.setRawHeader("Authorization", "Bearer "+token.toUtf8());
        auto *reply=net.post(req,QJsonDocument(QJsonObject{{"action",action},{"username",user},{"password",password},{"theme",theme}}).toJson(QJsonDocument::Compact));
        loading=true; info="Connecting securely…";emit changed();
        connect(reply,&QNetworkReply::finished,this,[this,reply,action](){
            const auto code=reply->attribute(QNetworkRequest::HttpStatusCodeAttribute).toInt();
            auto data=QJsonDocument::fromJson(reply->readAll()).object();
            if(code>=200&&code<300&&reply->error()==QNetworkReply::NoError){
                if(action=="logout"){name.clear();token.clear();appearance.clear();info="Signed out.";}
                else {
                    auto account=data.value("account").toObject();
                    if(data.contains("token"))token=data.value("token").toString();
                    name=account.value("username").toString();
                    appearance=account.value("preferences").toObject().value("theme").toString();
                    info=action=="preferences"?"Cloud preference saved.":"Signed in as "+name;
                }
            }else {
                if(code==401 && action!="login" && action!="register"){name.clear();token.clear();appearance.clear();}
                info=data.value("error").toString("Account service unavailable. Check your connection.");
            }
            loading=false;reply->deleteLater();emit changed();
        });
    }
signals:
    void changed();
};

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
    AccountBridge accounts;
    QQmlApplicationEngine engine;
    engine.rootContext()->setContextProperty("systemBridge",&bridge);
    engine.rootContext()->setContextProperty("accountBridge",&accounts);
    QObject::connect(&engine,&QQmlApplicationEngine::objectCreationFailed,&app,[](){QCoreApplication::exit(1);},Qt::QueuedConnection);
    engine.load(QUrl("qrc:/flow/ui/Main.qml"));
    if(app.arguments().contains("--smoke-test")) QTimer::singleShot(2000,&app,&QCoreApplication::quit);
    return app.exec();
}
#include "main.moc"
