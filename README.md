# NBA Points Prediction

A C# / .NET / ML.NET port of a Python scikit-learn model that predicts how many points an NBA player will score in a given game from historical box-score data.

The original project is [NBA_Points_Prediction_Model](https://github.com/Hani-Mahdi/NBA_Points_Prediction_Model). This repository follows the same pipeline, with data ingestion against the public NBA stats API, feature engineering, training, prediction, and analysis implemented in .NET.

## Pipeline

Run each stage from the repository root with the CLI project. Stages are meant to be run in order.

1. **ingest** — For each season, fetch regular-season team and player game logs from the NBA stats `leaguegamelog` endpoint and write cleaned CSVs (`game_logs_<year>.csv`, `player_logs_<year>.csv`) under `data/raw`. Columns are lowercased, dates are parsed, opponent abbreviation and id are derived from the matchup, a home flag is added, player logs keep rows with minutes greater than zero, and rows are sorted as in the original pipeline.
2. **features** — Build model features from the cleaned logs, including rolling 3-, 5-, and 10-game averages and standard deviations of points, minutes, and field-goal attempts, team points scored with the player, opponent points allowed, and a home/away flag.
3. **train** — Fit the regression model on a chronological 80/20 split of the feature rows (earlier games for training, later games for evaluation) and report mean absolute error (MAE) in points.
4. **predict** — Score new or held-out games with a trained model.
5. **analyze** — Inspect predictions, residuals, or other evaluation output from the trained model.

## Features

The model uses recent performance and game context, not just a single box score:

- Rolling 3-, 5-, and 10-game averages and standard deviations of points
- Rolling 3-, 5-, and 10-game averages of minutes and field-goal attempts
- Rolling team points scored in games with that player
- Rolling opponent points allowed
- Home flag

## Evaluation

Training uses a chronological 80/20 split so later games are not used to predict earlier ones. Performance is measured with mean absolute error (MAE), in points.

## Project layout

```
nba-points-csharp/
├── NbaPointsPrediction.sln
├── README.md
├── data/
│   ├── raw/                 # ingested game and player logs
│   ├── processed/v1/        # player feature files and predictions
│   └── reference/           # reference feature extracts
├── src/
│   ├── NbaPointsPrediction.Cli/         # stage runner
│   ├── NbaPointsPrediction.Core/        # features, training, prediction, analysis
│   └── NbaPointsPrediction.Ingestion/   # NBA stats client and season ingest
└── tests/
    └── NbaPointsPrediction.Tests/
```

## Build and run

From the repository root:

```bash
dotnet build
dotnet run --project src/NbaPointsPrediction.Cli -- <stage>
```

Replace `<stage>` with `ingest`, `features`, `train`, `predict`, or `analyze`. `pipeline` runs ingest, features and train in order, like `run_pipeline.py`; add `--skip-ingest` to start from existing CSVs.

Options:

- `--seasons <range>`: season end years for ingest, features and train (default `2018-2023`)
- `--season <year>`: season end year to predict (default `2025`)
- `--threshold <value>`: analysis error threshold (default `0.2`)
- `--data-dir <path>` and `--models-dir <path>`: default `data` and `models`

Predicting 2025 needs its feature file first:

```bash
dotnet run --project src/NbaPointsPrediction.Cli -- features --seasons 2018-2023
dotnet run --project src/NbaPointsPrediction.Cli -- features --seasons 2025
dotnet run --project src/NbaPointsPrediction.Cli -- train
dotnet run --project src/NbaPointsPrediction.Cli -- predict
dotnet run --project src/NbaPointsPrediction.Cli -- analyze
dotnet test
```

The model is ML.NET's ordinary least squares trainer (`Microsoft.ML.Mkl.Components`), the closest match to scikit-learn's `LinearRegression`, saved as an ML.NET model file (`models/points_regression_v1.zip`). On Linux it needs the Intel OpenMP runtime (`libiomp5.so`) on `LD_LIBRARY_PATH`, for example from the `intel-openmp` Python wheel.

The 16 model features are the same as the original `train.py`: 3/5/10-game points averages, 3/5-game minutes, field-goal attempts and free-throw attempts, 3-game opponent points allowed, 3/5/10-game team points with the player, 3/5-game points standard deviation, and home. Every rolling value is shifted by one game, so a row only uses earlier games.

Rolling windows follow the pandas code exactly, including how `groupby(...).shift(1).rolling(n)` rolls over consecutive table rows. For opponent points allowed that means the window runs over the game-and-team ordered table rather than strictly within one team. The generated 2023 feature file matches the original project's `player_features_2023.csv` on all rows and columns.

## Results

MAE is printed by the train stage. Training on seasons 2018 to 2023 (94,926 training rows, 23,732 test rows) gives an MAE of 4.76 points and R² of 0.53 on the chronological test split. A double-precision least-squares fit on the same rows gives the same MAE.

## Tech stack

- Language: C#
- Runtime: .NET 8
- Modeling: ML.NET 6 (OLS regression)
- Tests: xUnit
- Data source: public NBA statistics API (`stats.nba.com`)
