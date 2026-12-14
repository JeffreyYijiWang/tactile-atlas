#pragma once
#include "CoreMinimal.h"
#include "GameFramework/Actor.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "Corridor.generated.h"

class UProceduralMeshComponent;
class UMaterialInstanceDynamic;
class UCameraComponent;

UCLASS()
class ACorridorSurface:public AActor {
 GENERATED_BODY()
public:
 ACorridorSurface();
 virtual void BeginPlay() override;
 void Build(); void SetParameters();
 static float Hash(int X,int Z);
 static float Flake(float X,float Z,float Width,float Density,float Lift);
 float Base(float X,float Z) const;
 float Width() const {return ReferenceWidth*MetersPerMicron;}
 float Lift() const {return .4f*MetersPerMicron*Exaggeration;}
 static FVector ToWorld(float X,float Y,float Z){return FVector(Z*100,X*100,Y*100);}
 float ReferenceWidth=40,MetersPerMicron=.1f,Exaggeration=20,Density=1,Roughness=.55f;
 bool Geometry=true;
 int Triangles=0; double BuildMs=0;
 FVector2D Hero=FVector2D(-6.033333f,-.234375f);
 TArray<FVector> CameraPath;
 UPROPERTY() UProceduralMeshComponent* Terrain;
 UPROPERTY() UProceduralMeshComponent* Lifted;
 UPROPERTY() UMaterialInstanceDynamic* Material;
private:
 int Cols=0,Rows=0;float SpanX=40,SpanZ=60;
 TArray<float> Heights;
 void BuildHero();
};

UCLASS()
class ACorridorWalker:public ACharacter {
 GENERATED_BODY()
public:
 ACorridorWalker();
 virtual void BeginPlay() override;
 virtual void Tick(float DeltaTime) override;
 void Preset(int Index);void Place(const FVector& Eye,const FVector& Look);
 void ToggleMenu();void Switch(bool RealGeometry);
 UPROPERTY() UCameraComponent* Camera;
 UPROPERTY() ACorridorSurface* Surface;
 bool Menu=true,Replay=false,Fly=false;
 int View=2,PathIndex=0;
 float FrameMs=0;
 FString ExportFolder;
 float ExportAge=0;
 int ExportStage=0;
 bool ExportShot=false;
};

UCLASS()
class ACorridorHUD:public AHUD {
 GENERATED_BODY()
public:
 virtual void DrawHUD() override;
};

UCLASS()
class ACorridorGameMode:public AGameModeBase {
 GENERATED_BODY()
public:ACorridorGameMode();
};
