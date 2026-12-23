from django.shortcuts import render


def index(request):
    """Página de portada pública de Villa del Chef.

    Sirve la plantilla ``web/index.html`` con el portal público (ranking,
    pódium 3D, personajes y estado en vivo).
    """
    return render(request, 'web/index.html')
