#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until [ -f villa_chef_api/telemetry/apps.py ] && grep -q "'telemetry'\|\"telemetry\"\|telemetry.apps" villa_chef_api/villa_chef_api/settings.py; do sleep 30; done
bash Reports/Dispatch/oc_full.sh opencode/hy4-flash-free BACKEND_TELEMETRY backend_telemetry
