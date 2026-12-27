import zipfile,os,re,xml.dom.minidom as md
from xml.sax.saxutils import escape as e
W='Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx'
z=zipfile.ZipFile(W); its=[(i,z.read(i)) for i in z.infolist()]; z.close()
i=[k for k,(n,_) in enumerate(its) if n.filename=='word/document.xml'][0]; x=its[i][1].decode('utf-8')
assert 'Tarjeta CTM' not in x
def c(a,b):
    global x; assert x.count(a)==1,(x.count(a),a[:60]); x=x.replace(a,b)
def r(t,b=False): return '<w:r>'+('<w:rPr><w:b/></w:rPr>' if b else '')+'<w:t xml:space="preserve">'+e(t)+'</w:t></w:r>'
def p(t,lead=None): return '<w:p>'+(r(lead+' ',True) if lead else '')+r(t)+'</w:p>'
def h(t,n=2): return f'<w:p><w:pPr><w:pStyle w:val="Heading{n}"/></w:pPr>{r(t)}</w:p>'
def tabla(f,w=(4000,6100)):
    s='<w:tbl><w:tblPr><w:tblStyle w:val="TableGrid"/><w:tblW w:type="dxa" w:w="%d"/><w:tblLook w:firstColumn="1" w:firstRow="1" w:lastColumn="0" w:lastRow="0" w:noHBand="0" w:noVBand="1" w:val="04A0"/></w:tblPr><w:tblGrid>'%sum(w)+''.join(f'<w:gridCol w:w="{a}"/>' for a in w)+'</w:tblGrid>'
    for n,fila in enumerate(f):
        s+='<w:tr><w:trPr><w:cantSplit/></w:trPr>'+''.join(f'<w:tc><w:tcPr><w:tcW w:type="dxa" w:w="{a}"/></w:tcPr><w:p>{r(t,n==0)}</w:p></w:tc>' for a,t in zip(w,fila))+'</w:tr>'
    return s+'</w:tbl>'
def par(txt):  # xml del párrafo que contiene txt
    k=x.index(txt); a=max(x.rfind('<w:p>',0,k),x.rfind('<w:p ',0,k)); b=x.index('</w:p>',k)+6; return a,b
def tras(txt,nuevo):
    global x; assert x.count(txt)==1,(x.count(txt),txt); a,b=par(txt); x=x[:b]+nuevo+x[b:]
def antes(txt,nuevo):
    global x; assert x.count(txt)==1,(x.count(txt),txt); a,b=par(txt); x=x[:a]+nuevo+x[a:]
# --- capítulo 64
x=x.replace('Banco 5010','Banco Patito')
c('El Banco Patito es ficticio. No hay préstamos, vuelto manual ni bancos reales.','El Banco Patito es ficticio y no representa a ningún banco real. No hay vuelto manual. Los préstamos llegaron el 26 de diciembre con la Tarjeta CTM (sección 5).')
c('y préstamos en cuotas para ampliar el restaurante. Las tasas y los plazos están por definir.','y préstamos más grandes para ampliar el restaurante. Las tasas y los plazos están por definir.')
c('5. Datos y archivos','6. Datos y archivos')
cap=h('5. Cuentas, tarjetas y lo que viene')
cap+=p('Decisión del dueño del 26 de diciembre de 2026. El juego enseña a administrar la plata: muestra lo que se viene, informa y deja decidir. Nunca bloquea una compra ni corta la cocina.')
cap+=p('Llega una sola boleta por los tres servicios cada 7 días trabajados, según lo que se usó. Es cerca del 5 % de las ventas. La primera llega después del tutorial y a mitad de precio. Con más de 2 días de atraso hay un recargo único de 5 % y la luz titila al abrir.','Luz, agua y gas.')
cap+=p('Usa la plata propia, la del ahorro. Sirve para pagar las cuentas y las cuotas.','Tarjeta débito.')
cap+=p('CTM quiere decir Crédito Tranquilo Mensual. Es plata prestada, con comisión, y se abre en el nivel 3. El jugador ve cuánto va a pagar en total antes de firmar. Lo prestado también se puede apostar en Chef VS Chef.','Tarjeta CTM.')
cap+=tabla([('Regla de la CTM','Valor'),('Cupo','$100.000 en el nivel 3 y $25.000 más por nivel, hasta $500.000'),('Monto','Desde $10.000, de mil en mil. Máximo 3 préstamos a la vez'),('Cuotas y comisión','3 cuotas con 5 %, 6 con 10 % o 12 con 18 %'),('Cuándo se paga','Una cuota por día trabajado. Se cobra de la caja dejando siempre $10.000, o del ahorro')])
cap+=p('Si no se paga a tiempo:')
cap+=tabla([('Atraso','Qué pasa'),('Día 1','Recargo de 5 % y no se puede pedir más'),('Desde el día 2','2 % más por día. Los recargos nunca pasan del 30 % de la deuda'),('Día 3','Se apaga la máquina de tarjetas: los clientes pagan solo en efectivo'),('Día 5','Se pierden 10 puntos de reputación, una sola vez, y el cupo queda a la mitad durante 7 días trabajados')])
cap+=p('El banco y el resumen del día muestran las próximas cuentas y cuotas, y cuánto falta para la meta de ahorro que elija el jugador.','Lo que viene.')
antes('6. Datos y archivos',cap)
c('Scripts/UI/PhoneUIController.Banco.cs','Scripts/UI/PhoneUIController.Banco.cs y PhoneUIController.TarjetaCtm.cs. Las reglas están en Scripts/Economy: BancoAhorro.cs, TarjetaCtm.cs, CuentasDelMes.cs y Presupuesto.cs')
# --- capítulo 66
c('Se cambian de lugar dos platillos vecinos y, si quedan tres o más iguales en línea, se venden, desaparecen y caen otros.','Se cambian de lugar dos platillos vecinos, también en diagonal, y si quedan tres o más iguales en línea (horizontal, vertical o diagonal) se venden, desaparecen y caen otros. Hay 7 platillos distintos: con menos, las cadenas se hacen eternas.')
tras('Si se acaba el tiempo gana quien tenga más vida',
 p('Los golpes fuertes hacen caer billetes. Es solo un dibujo: no mueve plata. Al terminar, cada chef dice una frase escrita como habla en la vida real.','Billetes y frases.')
 +p('Se puede pelear en la cocina de noche, en el comedor, en la plaza o en el cerro. El cerro tiene el cielo animado: la luna cambia en cada ronda, pasan estrellas fugaces y también hay una versión de día, con sol, nubes y un cóndor.','Escenarios.')
 +p('La primera vez, el juego pregunta si eres nuevo en la pelea y ofrece una escuela de 10 lecciones cortas. Después queda en el botón APRENDER A PELEAR.','Escuela de pelea.')
 +h('4. Empate y ronda 4')
 +p('Decisión del dueño del 26 de diciembre de 2026. Un asalto termina en empate si los dos caen a la vez, o si se acaba el tiempo y la vida difiere en 5 % o menos. Si la partida completa queda empatada, una escena corta lo muestra y los dos chefs tienen 15 segundos para elegir: quedar empatados o ir al desempate final.')
 +p('Se juega solo si los dos la aceptan. Dura 60 segundos y lleva la canción más pesada. Si aun así quedan iguales, hay 15 segundos de golpe de oro: gana el primer golpe que entra. Nunca hay ronda 5. Con empate, las apuestas se devuelven y el ranking no lo cuenta como derrota.','Ronda 4.'))
c('Quien cae se levanta protegido por un momento. Si se acaba el tiempo gana quien tenga más vida, y si están iguales, quien vendió más.','Quien cae se levanta protegido por un momento. Si se acaba el tiempo gana quien tenga más vida; si la diferencia es de 5 % o menos, el asalto es empate.')
c('4. Dónde y con quién se juega','5. Dónde y con quién se juega')
k=x.index('Capítulo 66: Chef VS Chef'); j=x.index('5. Plan y estado',k); x=x[:j]+'6. Plan y estado'+x[j+len('5. Plan y estado'):]
c('Estado al 25 de diciembre de 2026','Estado al 26 de diciembre de 2026')
c('Escritas con las tres rondas y con pruebas automáticas','Escritas con los tres modos, el empate y la ronda 4, y con pruebas automáticas')
c('Dibujadas desde cero por Antigravity, sin recortes ni montajes','Dibujadas desde cero, sin recortes ni montajes. Las hace Codex; las primeras fueron de Antigravity')
c('Son 32 personajes; al 25 de diciembre están listos Camilo, Conny y Seba con uniforme negro.','Son 32 personajes; al 26 de diciembre hay 9 en el juego con uniforme negro: Conny, Camilo, Seba, Sebas, Diego Serena, Mario, Alex, Belial y Maty Hermano.')
# --- capítulo 67
n=h('Capítulo 67: Tutorial, Recetas Secretas, Recuerdos y Panel del Servidor',1)
n+=p('Resumen de lo que se sumó el 26 de diciembre de 2026 y no tenía capítulo propio.')
n+=h('1. Tutorial del comienzo')
n+=p('Don Mateo acompaña al jugador durante su primer cliente completo: caminar, abrir, tomar el pedido, comprar, cocinar, entregar y cobrar. El tutorial mira cómo va el servicio y retrocede solo si algo cambia. Mientras dura, el reloj se detiene, llega un cliente a la vez, nadie pierde la paciencia y se paga en efectivo. El botón ¿DÓNDE? señala el lugar que toca.')
n+=h('2. Recetas secretas')
n+=p('El jugador experimenta en la estación. Cuando falla siempre recibe una pista: qué ingrediente va bien, cuál sobra o si la técnica es otra. Repetir una mezcla que ya falló no gasta ingredientes. Lo aprendido queda en el Cuaderno de secretos del teléfono, y una receta sin descubrir se ve como ???.')
n+=h('3. Recuerdos')
n+=p('Son momentos cortos del restaurante basados en historias que el dueño revisó una por una. Un personaje dice un par de frases, el jugador elige entre dos respuestas y el servicio sigue.')
n+=tabla([('Recuerdo','Estado'),('Cuánto puede demorar un completo','En el juego'),('Te dejé el almuerzo en el microondas','En el juego'),('Carne mechada para la noche','Programado; falta crear el plato'),('Mis palitos de pollo','Programado; falta crear el plato'),('El pan de la mamá','Programado; se abre con la ciudad'),('La fiesta de la challa','Se abre con la ciudad; faltan las pistolas de agua y de burbujas'),('La tienda escondida del café','Se abre con la ciudad, en un pasaje cerca del hospital'),('La Pampilla','Pendiente para más adelante')])
n+=h('4. Panel del servidor')
n+=p('El servidor tiene una página privada para administradores, en /panel/. Muestra la actividad de los jugadores, las partidas y los errores. Entra solo quien tiene permiso, y tras 5 intentos fallidos hay que esperar 15 minutos. El juego funciona completo sin conexión; las estadísticas se envían solo si hay cuenta.')
n+=p('Funciona en el computador de desarrollo. Falta elegir dónde publicarlo.','Estado.')
k=x.rindex('<w:sectPr'); x=x[:k]+n+x[k:]
md.parseString(x.encode('utf-8'))
with zipfile.ZipFile(W+'.tmp','w',zipfile.ZIP_DEFLATED) as o:
    for m,(inf,d) in enumerate(its): o.writestr(inf,x.encode('utf-8') if m==i else d)
os.replace(W+'.tmp',W); print('OK')
