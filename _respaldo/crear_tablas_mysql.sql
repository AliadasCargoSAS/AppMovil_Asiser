CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;
ALTER DATABASE CHARACTER SET utf8mb4;

CREATE TABLE `Catalogos` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Tipo` int NOT NULL,
    `Nombre` varchar(120) CHARACTER SET utf8mb4 NOT NULL,
    `Nit` varchar(20) CHARACTER SET utf8mb4 NULL,
    `Activo` tinyint(1) NOT NULL,
    CONSTRAINT `PK_Catalogos` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE `Usuarios` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Nombres` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Cedula` varchar(10) CHARACTER SET utf8mb4 NOT NULL,
    `ClaveHash` varchar(256) CHARACTER SET utf8mb4 NOT NULL,
    `Rol` int NOT NULL,
    `Activo` tinyint(1) NOT NULL,
    `CreadoUtc` datetime(6) NOT NULL,
    `UltimoIngresoUtc` datetime(6) NULL,
    `FechaIngreso` date NULL,
    `Salario` decimal(14,2) NULL,
    `SedeId` int NULL,
    CONSTRAINT `PK_Usuarios` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Usuarios_Catalogos_SedeId` FOREIGN KEY (`SedeId`) REFERENCES `Catalogos` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `Notificaciones` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `UsuarioId` int NOT NULL,
    `ServicioId` int NULL,
    `Titulo` varchar(120) CHARACTER SET utf8mb4 NOT NULL,
    `Mensaje` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
    `Fecha` datetime(6) NOT NULL,
    `Leida` tinyint(1) NOT NULL,
    CONSTRAINT `PK_Notificaciones` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Notificaciones_Usuarios_UsuarioId` FOREIGN KEY (`UsuarioId`) REFERENCES `Usuarios` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `Servicios` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `Estado` int NOT NULL,
    `ClienteId` int NOT NULL,
    `CiudadId` int NOT NULL,
    `TipoDocumentoId` int NOT NULL,
    `OrdenServicio` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
    `AuxiliaresRequeridos` int NOT NULL DEFAULT 1,
    `InicioProgramado` datetime(6) NOT NULL,
    `FinProgramado` datetime(6) NOT NULL,
    `InicioReal` datetime(6) NULL,
    `FinReal` datetime(6) NULL,
    `Actividades` varchar(2000) CHARACTER SET utf8mb4 NULL,
    `Comentarios` varchar(2000) CHARACTER SET utf8mb4 NULL,
    `GeneraRecargo` tinyint(1) NULL,
    `RecargoClase` int NULL,
    `RecargoHoras` decimal(6,2) NULL,
    `RecargoPorcentaje` decimal(6,2) NULL,
    `CreadoPorId` int NOT NULL,
    `CreadoEn` datetime(6) NOT NULL,
    `Version` char(36) COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_Servicios` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Servicios_Catalogos_CiudadId` FOREIGN KEY (`CiudadId`) REFERENCES `Catalogos` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Servicios_Catalogos_ClienteId` FOREIGN KEY (`ClienteId`) REFERENCES `Catalogos` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Servicios_Catalogos_TipoDocumentoId` FOREIGN KEY (`TipoDocumentoId`) REFERENCES `Catalogos` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Servicios_Usuarios_CreadoPorId` FOREIGN KEY (`CreadoPorId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `ServicioAuxiliares` (
    `ServicioId` int NOT NULL,
    `UsuarioId` int NOT NULL,
    `RecargoValor` decimal(14,2) NULL,
    CONSTRAINT `PK_ServicioAuxiliares` PRIMARY KEY (`ServicioId`, `UsuarioId`),
    CONSTRAINT `FK_ServicioAuxiliares_Servicios_ServicioId` FOREIGN KEY (`ServicioId`) REFERENCES `Servicios` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ServicioAuxiliares_Usuarios_UsuarioId` FOREIGN KEY (`UsuarioId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `ServicioEventos` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ServicioId` int NOT NULL,
    `Etapa` int NOT NULL,
    `UsuarioId` int NOT NULL,
    `Fecha` datetime(6) NOT NULL,
    `Latitud` double NULL,
    `Longitud` double NULL,
    `Nota` varchar(300) CHARACTER SET utf8mb4 NULL,
    CONSTRAINT `PK_ServicioEventos` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ServicioEventos_Servicios_ServicioId` FOREIGN KEY (`ServicioId`) REFERENCES `Servicios` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ServicioEventos_Usuarios_UsuarioId` FOREIGN KEY (`UsuarioId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE `ServicioFotos` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ServicioId` int NOT NULL,
    `Archivo` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `TipoContenido` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    `SubidaPorId` int NOT NULL,
    `SubidaEn` datetime(6) NOT NULL,
    CONSTRAINT `PK_ServicioFotos` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ServicioFotos_Servicios_ServicioId` FOREIGN KEY (`ServicioId`) REFERENCES `Servicios` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE `ServicioTransportes` (
    `Id` int NOT NULL AUTO_INCREMENT,
    `ServicioId` int NOT NULL,
    `Medio` int NOT NULL,
    `Valor` decimal(14,2) NOT NULL,
    `Archivo` varchar(64) CHARACTER SET utf8mb4 NOT NULL,
    `TipoContenido` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    `UsuarioId` int NOT NULL,
    `Fecha` datetime(6) NOT NULL,
    CONSTRAINT `PK_ServicioTransportes` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_ServicioTransportes_Servicios_ServicioId` FOREIGN KEY (`ServicioId`) REFERENCES `Servicios` (`Id`) ON DELETE CASCADE,
    CONSTRAINT `FK_ServicioTransportes_Usuarios_UsuarioId` FOREIGN KEY (`UsuarioId`) REFERENCES `Usuarios` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

INSERT INTO `Catalogos` (`Id`, `Activo`, `Nit`, `Nombre`, `Tipo`)
VALUES (1, TRUE, '900000001-1', 'Cliente de prueba 1', 1),
(2, TRUE, '900000002-2', 'Cliente de prueba 2', 1),
(3, TRUE, NULL, 'Barranquilla', 2),
(4, TRUE, NULL, 'Bogotá', 2),
(5, TRUE, NULL, 'Bucaramanga', 2),
(6, TRUE, NULL, 'Buenaventura', 2),
(7, TRUE, NULL, 'Cali', 2),
(8, TRUE, NULL, 'Cartagena', 2),
(9, TRUE, NULL, 'Medellín', 2),
(10, TRUE, NULL, 'Remesa', 3),
(11, TRUE, NULL, 'Manifiesto', 3),
(12, TRUE, NULL, 'Orden de servicio', 3),
(13, TRUE, NULL, 'Bogotá', 5),
(14, TRUE, NULL, 'Barranquilla', 5),
(15, TRUE, NULL, 'Buenaventura', 5),
(16, TRUE, NULL, 'Cartagena', 5);

CREATE UNIQUE INDEX `IX_Catalogos_Tipo_Nit` ON `Catalogos` (`Tipo`, `Nit`);

CREATE UNIQUE INDEX `IX_Catalogos_Tipo_Nombre` ON `Catalogos` (`Tipo`, `Nombre`);

CREATE INDEX `IX_Notificaciones_UsuarioId_Leida_Fecha` ON `Notificaciones` (`UsuarioId`, `Leida`, `Fecha`);

CREATE INDEX `IX_ServicioAuxiliares_UsuarioId` ON `ServicioAuxiliares` (`UsuarioId`);

CREATE INDEX `IX_ServicioEventos_ServicioId` ON `ServicioEventos` (`ServicioId`);

CREATE INDEX `IX_ServicioEventos_UsuarioId` ON `ServicioEventos` (`UsuarioId`);

CREATE INDEX `IX_ServicioFotos_ServicioId` ON `ServicioFotos` (`ServicioId`);

CREATE INDEX `IX_Servicios_CiudadId` ON `Servicios` (`CiudadId`);

CREATE INDEX `IX_Servicios_ClienteId` ON `Servicios` (`ClienteId`);

CREATE INDEX `IX_Servicios_CreadoPorId` ON `Servicios` (`CreadoPorId`);

CREATE INDEX `IX_Servicios_Estado` ON `Servicios` (`Estado`);

CREATE INDEX `IX_Servicios_InicioProgramado` ON `Servicios` (`InicioProgramado`);

CREATE INDEX `IX_Servicios_TipoDocumentoId` ON `Servicios` (`TipoDocumentoId`);

CREATE INDEX `IX_ServicioTransportes_ServicioId` ON `ServicioTransportes` (`ServicioId`);

CREATE INDEX `IX_ServicioTransportes_UsuarioId` ON `ServicioTransportes` (`UsuarioId`);

CREATE UNIQUE INDEX `IX_Usuarios_Cedula` ON `Usuarios` (`Cedula`);

CREATE INDEX `IX_Usuarios_SedeId` ON `Usuarios` (`SedeId`);

INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
VALUES ('20261111144737_CrearBaseMySql', '9.0.22');

COMMIT;

