# Taller 6: Archivos Planos y Grafos

Aplicación de consola en C# y .NET que carga un mapa de calles y tareas de paquetes desde archivos planos. Calcula caminos mínimos entre ubicaciones con Dijkstra y busca un orden válido y corto para recoger y entregar todos los paquetes.

## Requisitos

- .NET 10 SDK

## Ejecución

Desde la carpeta del proyecto:

```bash
dotnet build
dotnet run -- city.txt packages.txt D
```

Los argumentos son las rutas del mapa, las tareas y la ubicación inicial. Si se ejecuta sin argumentos, el programa pregunta esos tres datos por consola:

```bash
dotnet run
```

El mapa usa una línea por calle con el formato `origen,destino,distancia,sentido`. `TwoWay` crea una conexión en ambos sentidos; `OneWay` solo permite viajar del origen al destino. El archivo de paquetes usa `ubicación,acción,número`, donde la acción es `Pickup` o `Delivery`.

El programa ignora líneas vacías y comentarios que comienzan con `#`. Valida el formato de los datos, las ubicaciones, las calles duplicadas, las acciones y que cada paquete tenga una recogida y una entrega. También comprueba que los puntos relevantes sean alcanzables respetando las calles de un solo sentido.

## Estrategia

El mapa se representa como un grafo dirigido ponderado con listas de adyacencia. Cada calle es una arista con su distancia en metros. Para cada ubicación que participa en una tarea y para el punto de inicio, se ejecuta Dijkstra. Así se obtiene la distancia mínima y el camino concreto entre cada par de ubicaciones relevantes, teniendo en cuenta que las distancias de ida y vuelta pueden ser diferentes.

No se prueban todas las permutaciones de las 60 tareas: incluso imponiendo que cada paquete se recoja antes de entregarlo, la cantidad de órdenes posibles es demasiado grande. En su lugar, el planificador combina varias heurísticas reproducibles (usa una semilla fija): crea una ruta inicial con vecino más cercano, construye otras rutas insertando paquetes en posiciones de menor costo y mejora las rutas mediante reubicación de paquetes y movimiento de paradas. También prueba perturbaciones para escapar de soluciones locales. Cada ruta conserva la regla de recoger antes de entregar; al final se verifica con `IsValid` y se calcula su distancia.

La heurística no garantiza encontrar el óptimo global. En este caso obtiene 30.38 km, igual al valor de referencia indicado para inserción, reubicación y reinicios en el enunciado.

## Salida completa: mapa y paquetes entregados

Comando ejecutado:

```bash
dotnet run -- city.txt packages.txt D
```

```text
Posición inicial: D
Paquetes: 30 Ubicaciones: 100 Calles: 142 (30 de un solo sentido)

1. En D: recoger paquete 18.
2. Ir de D a AR (1110 m): recoger paquete 20.
   Camino: D -> BT -> P -> CB -> AD -> AR
3. Ir de AR a BB (150 m): recoger paquete 16.
   Camino: AR -> BB
4. Ir de BB a AJ (400 m): recoger paquetes 23 y 26.
   Camino: BB -> AJ
5. Ir de AJ a BE (1660 m): recoger paquete 7.
   Camino: AJ -> BB -> AR -> AD -> CB -> P -> BT -> BE
6. Ir de BE a X (490 m): recoger paquete 12.
   Camino: BE -> E -> X
7. Ir de X a BU (560 m): recoger paquetes 8 y 28.
   Camino: X -> B -> BU
8. Ir de BU a CN (430 m): recoger paquetes 1, 2 y 3.
   Camino: BU -> CN
9. Ir de CN a AM (780 m): recoger paquete 30.
   Camino: CN -> BU -> AM
10. Ir de AM a AX (270 m): recoger paquete 17.
    Camino: AM -> AK -> AX
11. Ir de AX a AQ (170 m): recoger paquete 9.
    Camino: AX -> AQ
12. Ir de AQ a BS (250 m): recoger paquete 25.
    Camino: AQ -> BS
13. Ir de BS a CS (310 m): recoger paquete 19.
    Camino: BS -> CS
14. Ir de CS a CR (830 m): entregar paquete 20.
    Camino: CS -> BS -> CT -> CR
15. Ir de CR a CH (680 m): recoger paquete 10.
    Camino: CR -> BO -> CJ -> CH
16. Ir de CH a CV (510 m): entregar paquete 28.
    Camino: CH -> CJ -> CV
17. Ir de CV a CU (540 m): recoger paquete 15.
    Camino: CV -> BX -> CU
18. Ir de CU a M (1060 m): entregar paquete 1.
    Camino: CU -> CV -> W -> CM -> M
19. Ir de M a AE (430 m): entregar paquete 26.
    Camino: M -> CM -> AE
20. Ir de AE a AP (370 m): recoger paquete 5.
    Camino: AE -> AP
21. Ir de AP a BV (1290 m): entregar paquete 19.
    Camino: AP -> AM -> AK -> AX -> F -> BV
22. Ir de BV a AB (470 m): recoger paquete 4.
    Camino: BV -> AB
23. Ir de AB a BW (2360 m): entregar paquete 30.
    Camino: AB -> BV -> F -> AX -> S -> K -> N -> BW
24. Ir de BW a CL (270 m): recoger paquete 14.
    Camino: BW -> CL
25. Ir de CL a R (360 m): recoger paquetes 6 y 21.
    Camino: CL -> R
26. Ir de R a BN (810 m): entregar paquete 7.
    Camino: R -> CL -> BN
27. Ir de BN a AI (1130 m): recoger paquete 24.
    Camino: BN -> Y -> AV -> CG -> AI
28. Ir de AI a AO (170 m): entregar paquete 3 y recoger paquete 11.
    Camino: AI -> AO
29. Ir de AO a BM (720 m): entregar paquetes 2 y 10.
    Camino: AO -> AI -> AS -> BM
30. Ir de BM a BI (1750 m): recoger paquete 13.
    Camino: BM -> AS -> BH -> BL -> CO -> BI
31. Ir de BI a BY (990 m): entregar paquete 16.
    Camino: BI -> CO -> AZ -> V -> O -> BY
32. Ir de BY a Q (390 m): recoger paquetes 22 y 29.
    Camino: BY -> Q
33. Ir de Q a AA (1450 m): entregar paquete 12.
    Camino: Q -> BJ -> CI -> Z -> AA
34. Ir de AA a AC (900 m): entregar paquete 17.
    Camino: AA -> Z -> CI -> AC
35. Ir de AC a CD (130 m): entregar paquete 25.
    Camino: AC -> CD
36. Ir de CD a BF (710 m): entregar paquetes 18 y 23.
    Camino: CD -> BA -> AG -> BF
37. Ir de BF a AP (760 m): entregar paquetes 11 y 22.
    Camino: BF -> X -> B -> AP
38. Ir de AP a AT (350 m): entregar paquetes 14 y 15 y recoger paquete 27.
    Camino: AP -> AT
39. Ir de AT a AQ (200 m): entregar paquete 6.
    Camino: AT -> AQ
40. Ir de AQ a CT (350 m): entregar paquete 4.
    Camino: AQ -> BS -> CT
41. Ir de CT a T (1420 m): entregar paquetes 24 y 27.
    Camino: CT -> BK -> CV -> W -> CF -> T
42. Ir de T a BE (440 m): entregar paquete 21.
    Camino: T -> BE
43. Ir de BE a CP (460 m): entregar paquete 9.
    Camino: BE -> BT -> CP
44. Ir de CP a AD (670 m): entregar paquetes 5 y 13.
    Camino: CP -> BT -> P -> CB -> AD
45. Ir de AD a AR (280 m): entregar paquete 8.
    Camino: AD -> AR
46. Ir de AR a AJ (550 m): entregar paquete 29.
    Camino: AR -> BB -> AJ

Todos los paquetes fueron recogidos y entregados.
Recorrido total: 30.38 km
```

## Ejemplo pequeño resuelto

El ejemplo del enunciado usa estas entradas. Para probarlo, guárdelas como `city_mini.txt` y `packages_mini.txt`.

`city_mini.txt`:

```text
A,B,300,TwoWay
B,C,100,TwoWay
C,D,200,OneWay
B,E,250,TwoWay
E,F,150,TwoWay
D,F,400,TwoWay
F,G,120,TwoWay
```

`packages_mini.txt`:

```text
C,Pickup,1
G,Delivery,1
E,Pickup,2
D,Delivery,2
G,Pickup,3
A,Delivery,3
```

Ejecute el caso con inicio en `A`:

```bash
dotnet run -- city_mini.txt packages_mini.txt A
```

La salida óptima indicada por el enunciado es:

```text
Posición inicial: A
Paquetes: 3   Ubicaciones: 7      Calles: 7 (1 de un solo sentido)

1. Ir de A a E (550 m): recoger paquete 2.
   Camino: A -> B -> E
2. Ir de E a C (350 m): recoger paquete 1.
   Camino: E -> B -> C
3. Ir de C a D (200 m): entregar paquete 2.
   Camino: C -> D
4. Ir de D a G (520 m): entregar paquete 1 y recoger paquete 3.
   Camino: D -> F -> G
5. Ir de G a A (820 m): entregar paquete 3.
   Camino: G -> F -> E -> B -> A

Todos los paquetes fueron recogidos y entregados.
Recorrido total: 2.44 km
```
