# construire.sh [Leger|Complet] : fabrique et signe l'installateur ; FAUX=1 pour un essai vide
cd /e/IST_Network_Lab/Installateur; export MSYS_NO_PATHCONV=1; X=(/DSIGNER "/DSEUL=$1"); [ -n "$FAUX" ] && X+=(/DTaille=none '/DSource=E:\IST_Network_Lab\Installateur\faux' '/DSortie=E:\IST_Network_Lab\Installateur\essai')
/e/IST_Network_Lab/Outils/InnoSetup-nuget/x/tools/ISCC.exe "/Sdedsec=powershell -NoProfile -ExecutionPolicy Bypass -File E:\IST_Network_Lab\Signature\signer.ps1 \$p" "${X[@]}" IST-Network-Lab.iss 2>&1 | grep -i "error\|warn\|success\|abort\|column\|heure"
