var old = panels();
for (var i=0; i<old.length; i++) {
    if (old[i].location === "bottom") {
        old[i].location="top";
        old[i].height=36;
        old[i].floating=true;
        old[i].lengthMode="fill";
    }
}
var all=panels();
var hasDock=false;
for(var k=0;k<all.length;k++){if(all[k].location==="bottom")hasDock=true;}
if(!hasDock){
    var dock=new Panel;
    dock.location="bottom";
    dock.height=62;
    dock.floating=true;
    dock.lengthMode="fit";
    dock.alignment="center";
    var menu=dock.addWidget("org.kde.plasma.kickoff");
    var tasks=dock.addWidget("org.kde.plasma.icontasks");
    tasks.currentConfigGroup=["General"];
    tasks.writeConfig("launchers",["applications:flow-center.desktop","applications:org.kde.dolphin.desktop","applications:firefox-esr.desktop","applications:org.kde.konsole.desktop"]);
    dock.addWidget("org.kde.plasma.showdesktop");
}
var ds=desktops();
for(var d=0;d<ds.length;d++){
    ds[d].wallpaperPlugin="org.kde.image";
    ds[d].currentConfigGroup=["Wallpaper","org.kde.image","General"];
    ds[d].writeConfig("Image","file:///usr/share/wallpapers/FlowOS/contents/images/1920x1080.svg");
}
