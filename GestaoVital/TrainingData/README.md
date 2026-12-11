# Dataset sintético de consumo

`synthetic-consumption.csv` contém 104 observações semanais por medicamento para oito séries artificiais. Valores foram gerados com tendência, sazonalidade anual e ruído determinístico (seed 20261210). A coluna `synthetic=true` marca todos os registros. Este arquivo valida a pipeline SSA e não deve ser importado como consumo real ou misturado com movimentações do hospital.
