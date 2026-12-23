#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until [ -f villa_chef_api/saves/apps.py ] && grep -q "'saves'\|\"saves\"\|saves.apps" villa_chef_api/villa_chef_api/settings.py; do sleep 30; done
bash Reports/Dispatch/oc_full.sh opencode/mimo-v2.6-flash-free BACKEND_SAVES backend_saves
