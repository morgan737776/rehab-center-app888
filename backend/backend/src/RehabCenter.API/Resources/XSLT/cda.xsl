<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0" 
    xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
    xmlns:n1="urn:hl7-org:v3"
    exclude-result-prefixes="n1">
    
    <xsl:output method="html" encoding="UTF-8" indent="yes" doctype-public="-//W3C//DTD HTML 4.01 Transitional//EN"/>
    
    <xsl:template match="/">
        <html lang="ru">
            <head>
                <meta charset="UTF-8"/>
                <meta name="viewport" content="width=device-width, initial-scale=1.0"/>
                <title>Клинический документ CDA R2</title>
                <style type="text/css">
                    body {
                        font-family: 'Times New Roman', serif;
                        font-size: 12pt;
                        line-height: 1.5;
                        margin: 20mm;
                        padding: 0;
                        color: #000;
                        background: #fff;
                    }
                    
                    @media print {
                        body {
                            margin: 0;
                        }
                        .no-print {
                            display: none;
                        }
                        @page {
                            margin: 20mm;
                            size: A4;
                        }
                    }
                    
                    h1 {
                        font-size: 16pt;
                        font-weight: bold;
                        text-align: center;
                        margin: 20px 0;
                        padding-bottom: 10px;
                        border-bottom: 2px solid #000;
                    }
                    
                    h2 {
                        font-size: 14pt;
                        font-weight: bold;
                        margin-top: 20px;
                        margin-bottom: 10px;
                        padding-bottom: 5px;
                        border-bottom: 1px solid #000;
                    }
                    
                    h3 {
                        font-size: 13pt;
                        font-weight: bold;
                        margin-top: 15px;
                        margin-bottom: 8px;
                    }
                    
                    table {
                        width: 100%;
                        border-collapse: collapse;
                        margin: 15px 0;
                        page-break-inside: avoid;
                    }
                    
                    table th,
                    table td {
                        border: 1px solid #000;
                        padding: 8px;
                        text-align: left;
                        vertical-align: top;
                    }
                    
                    table th {
                        background-color: #f0f0f0;
                        font-weight: bold;
                        text-align: center;
                    }
                    
                    .header-table {
                        margin-bottom: 30px;
                    }
                    
                    .header-table td {
                        border: 1px solid #000;
                        padding: 10px;
                    }
                    
                    .label {
                        font-weight: bold;
                        width: 30%;
                    }
                    
                    .section {
                        margin: 20px 0;
                        page-break-inside: avoid;
                    }
                    
                    .section-content {
                        margin-left: 0;
                        margin-top: 10px;
                    }
                    
                    .list {
                        margin: 10px 0;
                        padding-left: 20px;
                    }
                    
                    .list-item {
                        margin: 5px 0;
                    }
                    
                    .empty-section {
                        color: #666;
                        font-style: italic;
                        margin: 10px 0;
                    }
                    
                    .metadata {
                        font-size: 10pt;
                        color: #666;
                        margin-top: 30px;
                        padding-top: 10px;
                        border-top: 1px solid #ccc;
                    }
                    
                    .footer {
                        margin-top: 40px;
                        padding-top: 20px;
                        border-top: 2px solid #000;
                        text-align: center;
                        font-size: 10pt;
                    }
                </style>
            </head>
            <body>
                <xsl:apply-templates select="n1:ClinicalDocument"/>
            </body>
        </html>
    </xsl:template>
    
    <!-- Основной шаблон для ClinicalDocument -->
    <xsl:template match="n1:ClinicalDocument">
        <!-- Заголовок документа -->
        <h1>
            <xsl:value-of select="n1:title"/>
        </h1>
        
        <!-- Шапка с основной информацией -->
        <table class="header-table">
            <tr>
                <td class="label">Медицинская организация:</td>
                <td>
                    <xsl:value-of select="n1:custodian/n1:assignedCustodian/n1:representedCustodianOrganization/n1:name"/>
                </td>
            </tr>
            <tr>
                <td class="label">Пациент:</td>
                <td>
                    <xsl:apply-templates select="n1:recordTarget/n1:patientRole/n1:patient/n1:name"/>
                </td>
            </tr>
            <tr>
                <td class="label">Дата рождения:</td>
                <td>
                    <xsl:value-of select="n1:recordTarget/n1:patientRole/n1:patient/n1:birthTime/@value"/>
                    <xsl:if test="n1:recordTarget/n1:patientRole/n1:patient/n1:birthTime/@value">
                        <xsl:call-template name="formatDate">
                            <xsl:with-param name="date" select="n1:recordTarget/n1:patientRole/n1:patient/n1:birthTime/@value"/>
                        </xsl:call-template>
                    </xsl:if>
                </td>
            </tr>
            <tr>
                <td class="label">Врач:</td>
                <td>
                    <xsl:apply-templates select="n1:author/n1:assignedAuthor/n1:assignedPerson/n1:name"/>
                </td>
            </tr>
            <tr>
                <td class="label">Дата документа:</td>
                <td>
                    <xsl:call-template name="formatDate">
                        <xsl:with-param name="date" select="n1:effectiveTime/@value"/>
                    </xsl:call-template>
                </td>
            </tr>
            <tr>
                <td class="label">ID документа:</td>
                <td>
                    <xsl:value-of select="n1:id/@root"/>
                    <xsl:if test="n1:id/@extension">
                        <xsl:text>.</xsl:text>
                        <xsl:value-of select="n1:id/@extension"/>
                    </xsl:if>
                </td>
            </tr>
        </table>
        
        <!-- Тело документа -->
        <xsl:apply-templates select="n1:component/n1:structuredBody"/>
        
        <!-- Метаданные -->
        <div class="metadata">
            <p><strong>Версия:</strong> <xsl:value-of select="n1:versionNumber/@value"/></p>
            <p><strong>Язык:</strong> <xsl:value-of select="n1:languageCode/@code"/></p>
            <p><strong>Тип документа:</strong> <xsl:value-of select="n1:code/@displayName"/></p>
        </div>
        
        <!-- Подвал -->
        <div class="footer">
            <p>Документ сгенерирован автоматически системой RehabCenter Manager</p>
            <p>Соответствует стандарту HL7 CDA R2</p>
        </div>
    </xsl:template>
    
    <!-- Шаблон для структурированного тела документа -->
    <xsl:template match="n1:structuredBody">
        <xsl:apply-templates select="n1:component/n1:section"/>
    </xsl:template>
    
    <!-- Шаблон для секций документа -->
    <xsl:template match="n1:section">
        <div class="section">
            <h2>
                <xsl:value-of select="n1:title"/>
            </h2>
            
            <div class="section-content">
                <xsl:choose>
                    <!-- Если есть текст -->
                    <xsl:when test="n1:text">
                        <xsl:apply-templates select="n1:text"/>
                    </xsl:when>
                    <!-- Если есть вложенные секции -->
                    <xsl:when test="n1:component/n1:section">
                        <xsl:apply-templates select="n1:component/n1:section"/>
                    </xsl:when>
                    <!-- Если есть записи -->
                    <xsl:when test="n1:entry">
                        <xsl:apply-templates select="n1:entry"/>
                    </xsl:when>
                    <!-- Пустая секция -->
                    <xsl:otherwise>
                        <div class="empty-section">Секция не содержит данных</div>
                    </xsl:otherwise>
                </xsl:choose>
            </div>
        </div>
    </xsl:template>
    
    <!-- Шаблон для текста секции -->
    <xsl:template match="n1:text">
        <xsl:apply-templates/>
    </xsl:template>
    
    <!-- Шаблон для параграфов -->
    <xsl:template match="n1:paragraph">
        <p>
            <xsl:apply-templates/>
        </p>
    </xsl:template>
    
    <!-- Шаблон для списков -->
    <xsl:template match="n1:list">
        <ul class="list">
            <xsl:apply-templates select="n1:item"/>
        </ul>
    </xsl:template>
    
    <!-- Шаблон для элементов списка -->
    <xsl:template match="n1:item">
        <li class="list-item">
            <xsl:apply-templates/>
        </li>
    </xsl:template>
    
    <!-- Шаблон для таблиц -->
    <xsl:template match="n1:table">
        <table>
            <xsl:if test="n1:thead">
                <thead>
                    <xsl:apply-templates select="n1:thead/n1:tr"/>
                </thead>
            </xsl:if>
            <xsl:if test="n1:tbody">
                <tbody>
                    <xsl:apply-templates select="n1:tbody/n1:tr"/>
                </tbody>
            </xsl:if>
        </table>
    </xsl:template>
    
    <!-- Шаблон для строк таблицы -->
    <xsl:template match="n1:tr">
        <tr>
            <xsl:apply-templates/>
        </tr>
    </xsl:template>
    
    <!-- Шаблон для ячеек таблицы -->
    <xsl:template match="n1:td | n1:th">
        <xsl:element name="{local-name()}">
            <xsl:if test="@colspan">
                <xsl:attribute name="colspan">
                    <xsl:value-of select="@colspan"/>
                </xsl:attribute>
            </xsl:if>
            <xsl:if test="@rowspan">
                <xsl:attribute name="rowspan">
                    <xsl:value-of select="@rowspan"/>
                </xsl:attribute>
            </xsl:if>
            <xsl:apply-templates/>
        </xsl:element>
    </xsl:template>
    
    <!-- Шаблон для записей (entries) -->
    <xsl:template match="n1:entry">
        <div class="entry">
            <xsl:apply-templates/>
        </div>
    </xsl:template>
    
    <!-- Шаблон для имен -->
    <xsl:template match="n1:name">
        <xsl:for-each select="n1:family | n1:given | n1:prefix | n1:suffix">
            <xsl:value-of select="."/>
            <xsl:if test="position() != last()">
                <xsl:text> </xsl:text>
            </xsl:if>
        </xsl:for-each>
    </xsl:template>
    
    <!-- Шаблон для форматирования даты -->
    <xsl:template name="formatDate">
        <xsl:param name="date"/>
        <xsl:if test="$date">
            <xsl:variable name="year" select="substring($date, 1, 4)"/>
            <xsl:variable name="month" select="substring($date, 5, 2)"/>
            <xsl:variable name="day" select="substring($date, 7, 2)"/>
            <xsl:variable name="hour" select="substring($date, 9, 2)"/>
            <xsl:variable name="minute" select="substring($date, 11, 2)"/>
            
            <xsl:value-of select="$day"/>.<xsl:value-of select="$month"/>.<xsl:value-of select="$year"/>
            <xsl:if test="$hour and $minute">
                <xsl:text> </xsl:text>
                <xsl:value-of select="$hour"/>:<xsl:value-of select="$minute"/>
            </xsl:if>
        </xsl:if>
    </xsl:template>
    
    <!-- Шаблон по умолчанию для всех остальных элементов -->
    <xsl:template match="*">
        <xsl:apply-templates/>
    </xsl:template>
    
    <!-- Игнорируем комментарии и инструкции -->
    <xsl:template match="comment() | processing-instruction()"/>
    
</xsl:stylesheet>


