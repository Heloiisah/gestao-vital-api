-- 3. medicamento
INSERT INTO medicamento (id_medicamento, nome, principio_ativo, descricao, dosagem, forma_farmaceutica, unidade_medida, tipo_medicamento, classificacao_tarja, exige_prescricao) VALUES
(1, 'Dipirona 500mg', 'Dipirona sódica', 'Analgésico e antitérmico', '500 mg', 'Comprimido', 'comprimido', 'Analgésico', 'Sem tarja', 'Não'),
(2, 'Paracetamol 750mg', 'Paracetamol', 'Analgésico e antitérmico', '750 mg', 'Comprimido', 'comprimido', 'Analgésico', 'Sem tarja', 'Não'),
(3, 'Amoxicilina 500mg', 'Amoxicilina', 'Antibiótico de amplo espectro', '500 mg', 'Cápsula', 'cápsula', 'Antibiótico', 'Tarja vermelha', 'Sim'),
(4, 'Ibuprofeno 600mg', 'Ibuprofeno', 'Anti-inflamatório não esteroidal', '600 mg', 'Comprimido', 'comprimido', 'Anti-inflamatório', 'Sem tarja', 'Não'),
(5, 'Omeprazol 20mg', 'Omeprazol', 'Inibidor de bomba de prótons', '20 mg', 'Cápsula', 'cápsula', 'Antiulceroso', 'Sem tarja', 'Não'),
(6, 'Losartana 50mg', 'Losartana potássica', 'Anti-hipertensivo', '50 mg', 'Comprimido', 'comprimido', 'Anti-hipertensivo', 'Tarja vermelha', 'Sim'),
(7, 'Dexametasona 4mg/mL', 'Dexametasona', 'Corticoide injetável', '4 mg/mL', 'Solução injetável', 'ampola', 'Corticoide', 'Tarja vermelha', 'Sim'),
(8, 'Morfina 10mg/mL', 'Sulfato de morfina', 'Opioide para dor intensa. Controle especial', '10 mg/mL', 'Solução injetável', 'ampola', 'Opioide', 'Tarja preta', 'Sim - retenção de receita'),
(9, 'Diazepam 10mg', 'Diazepam', 'Ansiolítico e relaxante muscular', '10 mg', 'Comprimido', 'comprimido', 'Ansiolítico', 'Tarja preta', 'Sim - retenção de receita'),
(10, 'Soro Fisiológico 0,9%', 'Cloreto de sódio', 'Solução para hidratação e diluição', '0,9%', 'Solução', 'frasco 500 mL', 'Solução', 'Sem tarja', 'Não'),
(11, 'Insulina NPH', 'Insulina humana NPH', 'Insulina de ação intermediária', '100 UI/mL', 'Suspensão injetável', 'frasco', 'Hormônio', 'Tarja vermelha', 'Sim'),
(12, 'Ceftriaxona 1g', 'Ceftriaxona sódica', 'Antibiótico injetável', '1 g', 'Pó para solução', 'frasco-ampola', 'Antibiótico', 'Tarja vermelha', 'Sim');


SELECT * FROM medicamento;