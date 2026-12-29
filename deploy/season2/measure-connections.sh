#!/usr/bin/env bash
# Measures the connection of every player who is online, as the kernel of the server sees it: delay, resent packets
# and stalls (sent data which waited 2 seconds or more for an answer). It only reads. Run it on the VPS:
#
#   bash measure-connections.sh [minutes]   (10 by default)
MIN=${1:-10}
PID=${GAME_PID:-$(sudo docker inspect -f '{{.State.Pid}}' openmu-season2)} || exit 1
echo "Medindo por $MIN minuto(s)..."
FIM=$((SECONDS + MIN * 60))
while [ $SECONDS -lt $FIM ]; do
  echo "T $(date +%H:%M:%S)"
  sudo nsenter -t "$PID" -n ss -Htin state established '( sport >= :45901 and sport <= :45909 )'
  sleep 2
done | awk '
/^T /{t=$2; next}
/^[0-9]/{p=$4; sub(/^\[?(::ffff:)?/,"",p); sub(/\]:/,":",p); if(!(p in ini)){ini[p]=t; ord[++n]=p} fim[p]=t; next}
p!=""{
  s=0; r=0; u=0; k=0
  for(i=1;i<=NF;i++){split($i,a,":")
    if(a[1]=="rtt"){split(a[2],b,"/"); r=b[1]}
    if(a[1]=="lastack") k=a[2]
    if(a[1]=="unacked") u=a[2]
    if(a[1]=="segs_out") s=a[2]
    if(a[1]=="retrans"){split(a[2],b,"/"); re[p]=b[2]}}
  so[p]=s; soma[p]+=r; c[p]++; if(r>mx[p]) mx[p]=r
  if(u>0 && k>=2000){tr[p]++; if(k>pior[p]){pior[p]=k; quando[p]=t}}
}
END{
  printf "%-24s %-8s %-8s %9s %9s %9s %7s %s\n","jogador (ip:porta)","de","ate","atraso","pior","reenvios","travas","maior trava"
  for(j=1;j<=n;j++){p=ord[j]; if(!c[p]) continue
    printf "%-24s %-8s %-8s %7dms %7dms %8.1f%% %7d %s\n",p,ini[p],fim[p],soma[p]/c[p],mx[p],so[p]?100*re[p]/so[p]:0,tr[p],tr[p]?sprintf("%.1fs as %s",pior[p]/1000,quando[p]):"-"}
}'
