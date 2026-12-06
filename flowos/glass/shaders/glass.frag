#version 440
layout(location=0) in vec2 qt_TexCoord0;
layout(location=0) out vec4 fragColor;
layout(std140,binding=0) uniform buf {
    mat4 qt_Matrix;
    float qt_Opacity;
    vec2 sourceSize;
    vec2 panelOrigin;
    vec2 panelSize;
    float radius;
    float strength;
    float frost;
} ubuf;
layout(binding=1) uniform sampler2D source;
float roundedBox(vec2 p,vec2 b,float r) {
    vec2 q=abs(p)-b+r;
    return length(max(q,0.0))+min(max(q.x,q.y),0.0)-r;
}
vec2 safeUV(vec2 p){return clamp(p,vec2(.001),vec2(.999));}
void main(){
    vec2 size=max(ubuf.panelSize,vec2(1.0));
    vec2 sourcePx=max(ubuf.sourceSize,vec2(1.0));
    vec2 p=(qt_TexCoord0-.5)*size;
    float r=clamp(ubuf.radius,1.0,min(size.x,size.y)*.5);
    float d=roundedBox(p,size*.5-vec2(1.0),r);
    float mask=1.0-smoothstep(-1.0,1.0,d);
    float edge=exp(-abs(d)*.065);
    vec2 gradient=vec2(roundedBox(p+vec2(1,0),size*.5-1.0,r)-roundedBox(p-vec2(1,0),size*.5-1.0,r),roundedBox(p+vec2(0,1),size*.5-1.0,r)-roundedBox(p-vec2(0,1),size*.5-1.0,r));
    vec2 normal=gradient/max(length(gradient),.001);
    vec2 uv=(ubuf.panelOrigin+qt_TexCoord0*size)/sourcePx;
    vec2 bent=uv-normal*(edge*ubuf.strength)/sourcePx;
    vec3 col=vec3(0.0);
    float weight=0.0;
    for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++){
        vec2 offset=vec2(x,y)*max(0.1,ubuf.frost)/sourcePx;
        float w=exp(-float(x*x+y*y)*.22);
        col+=texture(source,safeUV(bent+offset)).rgb*w;
        weight+=w;
    }
    col/=weight;
    vec2 dispersion=normal*edge*2.2/sourcePx;
    col.r=mix(col.r,texture(source,safeUV(bent+dispersion)).r,edge*.45);
    col.b=mix(col.b,texture(source,safeUV(bent-dispersion)).b,edge*.45);
    col=mix(col,vec3(.10,.15,.24),.27);
    float glint=max(0.0,dot(normal,normalize(vec2(-.6,-1.0))))*edge;
    col+=vec3(.38,.43,.48)*glint+vec3(.08)*edge;
    float border=1.0-smoothstep(.0,1.6,abs(d+1.0));
    col=mix(col,vec3(.78,.91,1.0),border*.32);
    fragColor=vec4(col*mask,mask)*ubuf.qt_Opacity;
}
