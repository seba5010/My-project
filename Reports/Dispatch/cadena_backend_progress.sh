#!/bin/bash
cd "/d/escritorio/juego creado/My project"
until [ -f villa_chef_api/progress/apps.py ] && grep -q "'progress'\|\"progress\"\|progress.apps" villa_chef_api/villa_chef_api/settings.py; do sleep 30; done
bash Reports/Dispatch/oc_full.sh opencode/flint-v1.1-free BACKEND_PROGRESS backend_progress
