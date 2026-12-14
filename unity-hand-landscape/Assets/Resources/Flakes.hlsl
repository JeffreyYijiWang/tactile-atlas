float flakeHash(int2 p) {
 uint n=(uint)p.x*374761393u+(uint)p.y*668265263u+17u;
 n=(n^(n>>13))*1274126177u;n=n^(n>>16);return (n&65535u)/65535.0;
}
float flakeNoise(float2 p,int period) {
 int2 c=(int2)floor(p);float2 t=frac(p);t=t*t*(3-2*t);
 int2 a=((c%period)+period)%period,b=(a+1)%period;
 return lerp(lerp(flakeHash(a),flakeHash(int2(b.x,a.y)),t.x),lerp(flakeHash(int2(a.x,b.y)),flakeHash(b),t.x),t.y);
}
float flakeHeight(float2 world,float width,float density,float lift) {
 float2 p=world/max(.25,width)*sqrt(density);int2 cell=(int2)floor(p);
 float d1=1e9,d2=1e9,r=0;float2 delta=0;
 [unroll]for(int j=-1;j<=1;j++)[unroll]for(int i=-1;i<=1;i++){
  int2 c=cell+int2(i,j);float h=flakeHash(c);float2 d=p-(float2(c)+.15+.7*float2(h,flakeHash(c+int2(93,57))));float dist=dot(d,d);
  if(dist<d1){d2=d1;d1=dist;delta=d;r=h;}else d2=min(d2,dist);
 }
 float gap=d2-d1;float rim=exp(-pow((gap-.09)/.05,2));float plate=smoothstep(0,.04,gap);
 float corner=pow(saturate(dot(delta,float2(cos(r*6.283),sin(r*6.283)))/max(.01,length(delta))),6);
 return lift*(plate*(.15+.08*r)+rim*(.12+.75*corner));
}
