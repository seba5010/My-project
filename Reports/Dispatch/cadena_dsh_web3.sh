#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until [ -f Reports/L1_04/dsh_FIX_TELEFONO2.done ]; do sleep 20; done
bash Reports/Dispatch/dsh/cola_dsh.sh WEB_PAGINA3
