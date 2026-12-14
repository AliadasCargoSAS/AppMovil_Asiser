---
name: mobile-ui-design
description: Usar al diseñar pantallas, colores, tipografía, componentes o flujos de la app móvil corporativa MAUI, para que sea clara, consistente y accesible.
---

# Diseño UI/UX para app móvil corporativa

Principios de diseño para una app que usan empleados en su trabajo diario: debe ser rápida de entender, difícil de usar mal y cómoda en uso prolongado.

## Principios

1. **Claridad antes que decoración.** Cada pantalla tiene un objetivo principal y una acción principal visible.
2. **Consistencia.** Mismo componente, mismo comportamiento en toda la app.
3. **Menos pasos.** Si una tarea frecuente toma más de 3 toques, rediséñala.
4. **Pensada para el campo.** Puede usarse de pie, con una mano, con sol o con mala señal.

## Sistema de diseño

Todo se define una sola vez en `Resources/Styles/Colors.xaml` y `Styles.xaml`.

### Colores (tokens)

| Token | Uso |
|---|---|
| `Primary` | Acción principal, elementos activos |
| `PrimaryDark` | Estado presionado |
| `Secondary` | Acciones secundarias, acentos |
| `Surface` / `Background` | Fondos de tarjetas y páginas |
| `TextPrimary` / `TextSecondary` | Texto principal y de apoyo |
| `Success` / `Warning` / `Error` / `Info` | Estados del sistema |
| `Border` | Separadores y bordes de campos |

- Usa el color de marca de la empresa como `Primary`, y como máximo un color de acento.
- Define ambos temas (claro y oscuro) con `AppThemeBinding`.
- Contraste mínimo **4.5:1** para texto normal y **3:1** para texto grande e iconos.
- Nunca comuniques un estado solo con color: acompáñalo de icono o texto.

### Tipografía

Una sola familia (por ejemplo Inter, Roboto o la de la marca) con una escala fija:

| Estilo | Tamaño | Uso |
|---|---|---|
| `Display` | 28 | Título de pantalla principal |
| `Title` | 22 | Títulos de página |
| `Subtitle` | 18 | Encabezados de sección |
| `Body` | 16 | Texto general (nunca menos de 14) |
| `Caption` | 13 | Ayudas, metadatos |

### Espaciado

Escala de múltiplos de 4: **4, 8, 12, 16, 24, 32**. Márgenes laterales de página: 16. Separación entre secciones: 24.

### Formas

Radio de esquinas consistente: 8 en botones y campos, 12 en tarjetas.

## Componentes

- **Botones:** un solo botón primario por pantalla. Altura mínima 48. Texto con verbo claro ("Guardar pedido", no "OK").
- **Áreas táctiles:** mínimo **48x48** dp.
- **Campos de formulario:** etiqueta siempre visible (no solo placeholder), teclado adecuado (`Keyboard="Numeric"`, `Email`, `Telephone`), mensaje de error debajo del campo, en rojo y con texto.
- **Listas:** usa tarjetas o filas con la información más importante arriba a la izquierda y la acción o estado a la derecha.
- **Iconos:** un solo set (Material Symbols o Fluent), con etiqueta de texto en la navegación.

## Navegación

- **Tab bar inferior** con 3 a 5 secciones principales.
- Acciones destructivas (eliminar, cancelar pedido) siempre con confirmación.
- El botón "atrás" del sistema debe funcionar siempre como se espera.

## Estados y feedback

Cada pantalla diseña sus cuatro estados:

- **Cargando:** skeleton o `ActivityIndicator`; deshabilita el botón mientras procesa.
- **Vacío:** ilustración o icono, mensaje que explique por qué está vacío y una acción ("Crear el primer pedido").
- **Error:** mensaje en lenguaje humano ("No pudimos conectar. Revisa tu internet") y botón "Reintentar".
- **Éxito:** confirmación breve (toast o snackbar) y no bloqueante.

Sin conexión: muestra un aviso visible y deja claro qué datos están guardados localmente.

## Textos (microcopy)

- Tutea o usa "usted" de forma consistente en toda la app.
- Frases cortas y directas. Nada de jerga técnica ni códigos de error para el usuario.
- Fechas, números y moneda con el formato local (`es-CO`).

## Accesibilidad

- `SemanticProperties.Description` en imágenes e iconos con significado.
- `SemanticProperties.HeadingLevel` en títulos.
- La app debe seguir siendo usable con el tamaño de fuente del sistema aumentado.
- Prueba con TalkBack activado al menos las pantallas principales.

## Checklist de una pantalla nueva

- [ ] Tiene un objetivo y una acción principal clara.
- [ ] Usa solo tokens de color, tipografía y espaciado del sistema.
- [ ] Áreas táctiles de 48 dp o más.
- [ ] Estados de cargando, vacío, error y éxito diseñados.
- [ ] Se ve bien en modo claro y oscuro.
- [ ] Probada en un celular pequeño y uno grande.
