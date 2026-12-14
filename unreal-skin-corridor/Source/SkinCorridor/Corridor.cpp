#include "Corridor.h"
#include "Modules/ModuleManager.h"
#include "ProceduralMeshComponent.h"
#include "KismetProceduralMeshLibrary.h"
#include "Materials/MaterialInstanceDynamic.h"
#include "Camera/CameraComponent.h"
#include "Components/CapsuleComponent.h"
#include "Components/DirectionalLightComponent.h"
#include "Engine/DirectionalLight.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "Engine/Canvas.h"
#include "Engine/Engine.h"
#include "EngineUtils.h"
#include "Misc/FileHelper.h"
#include "Misc/Paths.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "HighResScreenshot.h"
#include "UnrealClient.h"
#include "Misc/CommandLine.h"
#include "Misc/Parse.h"

IMPLEMENT_PRIMARY_GAME_MODULE(FDefaultGameModuleImpl,SkinCorridor,"SkinCorridor");

static void FillSection(UProceduralMeshComponent* Mesh,const TArray<FVector>& V,const TArray<int32>& T,const TArray<FVector2D>& UV){
 // This grid already shares vertices. Avoid the library's all-pairs overlap
 // search, which is quadratic and stalls on a 197k-vertex terrain.
 TArray<FVector> Normals;Normals.SetNumZeroed(V.Num());TArray<FProcMeshTangent> Tangents;Tangents.SetNum(V.Num());
 for(int I=0;I<T.Num();I+=3){int A=T[I],B=T[I+1],C=T[I+2];FVector N=FVector::CrossProduct(V[C]-V[A],V[B]-V[A]);Normals[A]+=N;Normals[B]+=N;Normals[C]+=N;}
 for(int I=0;I<V.Num();I++){Normals[I].Normalize();FVector Axis=FVector(0,1,0);FVector Tangent=(Axis-Normals[I]*FVector::DotProduct(Axis,Normals[I])).GetSafeNormal();if(Tangent.IsNearlyZero())Tangent=FVector(1,0,0);Tangents[I]=FProcMeshTangent(Tangent,false);}
 Mesh->CreateMeshSection_LinearColor(0,V,T,Normals,UV,TArray<FLinearColor>(),Tangents,true);
 Mesh->SetCollisionEnabled(ECollisionEnabled::QueryAndPhysics);Mesh->SetCollisionResponseToAllChannels(ECR_Block);
}
ACorridorSurface::ACorridorSurface(){
 Terrain=CreateDefaultSubobject<UProceduralMeshComponent>(TEXT("Terrain"));SetRootComponent(Terrain);Terrain->bUseComplexAsSimpleCollision=true;
 Lifted=CreateDefaultSubobject<UProceduralMeshComponent>(TEXT("LiftedFlake"));Lifted->SetupAttachment(Terrain);Lifted->bUseComplexAsSimpleCollision=true;
}
float ACorridorSurface::Hash(int X,int Z){uint32 N=uint32(X)*374761393u+uint32(Z)*668265263u+17u;N=(N^(N>>13))*1274126177u;N^=N>>16;return float(N&65535u)/65535.f;}
float ACorridorSurface::Flake(float X,float Z,float W,float D,float L){
 FVector2D P=FVector2D(X,Z)/FMath::Max(.25f,W)*FMath::Sqrt(D),Delta;
 int IX=FMath::FloorToInt(P.X),IZ=FMath::FloorToInt(P.Y);float A=1e9f,B=1e9f,R=0;
 for(int J=-1;J<=1;J++)for(int I=-1;I<=1;I++){float H=Hash(IX+I,IZ+J);FVector2D Q=P-FVector2D(IX+I+.15f+.7f*H,IZ+J+.15f+.7f*Hash(IX+I+93,IZ+J+57));float Dist=Q.SizeSquared();if(Dist<A){B=A;A=Dist;Delta=Q;R=H;}else B=FMath::Min(B,Dist);}
 float Gap=B-A,Rim=FMath::Exp(-FMath::Square((Gap-.09f)/.05f)),T=FMath::Clamp(Gap/.04f,0.f,1.f);T=T*T*(3-2*T);
 float Corner=FMath::Pow(FMath::Clamp(float(FVector2D::DotProduct(Delta,FVector2D(FMath::Cos(R*6.283f),FMath::Sin(R*6.283f)))/FMath::Max(.01,Delta.Size())),0.f,1.f),6);
 return L*(T*(.15f+.08f*R)+Rim*(.12f+.75f*Corner));
}
void ACorridorSurface::BeginPlay(){
 Super::BeginPlay();TArray<uint8> Bytes;
 if(!FFileHelper::LoadFileToArray(Bytes,*(FPaths::ProjectContentDir()/TEXT("SkinData/terrain.bytes")))||Bytes.Num()<16){UE_LOG(LogTemp,Error,TEXT("Missing shared terrain.bytes"));return;}
 FMemory::Memcpy(&Cols,Bytes.GetData(),4);FMemory::Memcpy(&Rows,Bytes.GetData()+4,4);FMemory::Memcpy(&SpanX,Bytes.GetData()+8,4);FMemory::Memcpy(&SpanZ,Bytes.GetData()+12,4);
 if(Cols<2||Rows<2||int64(Cols)*Rows*4+16!=Bytes.Num()){UE_LOG(LogTemp,Error,TEXT("Invalid shared terrain header"));Cols=Rows=0;return;}
 Heights.SetNumUninitialized(Cols*Rows);FMemory::Memcpy(Heights.GetData(),Bytes.GetData()+16,Heights.Num()*4);
 FString Text;FFileHelper::LoadFileToString(Text,*(FPaths::ProjectContentDir()/TEXT("SkinData/manifest.json")));TSharedPtr<FJsonObject> Json;
 if(FJsonSerializer::Deserialize(TJsonReaderFactory<>::Create(Text),Json)&&Json.IsValid()){
  auto H=Json->GetObjectField(TEXT("hero"));Hero=FVector2D(H->GetNumberField(TEXT("x")),H->GetNumberField(TEXT("z")));
  for(auto P:Json->GetArrayField(TEXT("path"))){auto O=P->AsObject();CameraPath.Add(ToWorld(O->GetNumberField(TEXT("x")),O->GetNumberField(TEXT("y")),O->GetNumberField(TEXT("z"))));}
 }
 UMaterialInterface* Parent=LoadObject<UMaterialInterface>(nullptr,TEXT("/Game/M_Corridor.M_Corridor"));
 if(Parent){Material=UMaterialInstanceDynamic::Create(Parent,this);Terrain->SetMaterial(0,Material);Lifted->SetMaterial(0,Material);}else UE_LOG(LogTemp,Error,TEXT("Missing corridor material"));
 Build();
 auto Light=GetWorld()->SpawnActor<ADirectionalLight>();Light->SetActorRotation(FRotator(-14,-35,0));Light->GetLightComponent()->SetIntensity(3);Light->GetLightComponent()->SetLightColor(FLinearColor(1,.83f,.67f));
 UE_LOG(LogTemp,Display,TEXT("CORRIDOR_READY shared terrain %d x %d triangles %d"),Cols,Rows,Triangles);
}
float ACorridorSurface::Base(float X,float Z) const {
 if(Heights.IsEmpty())return 0;
 float U=FMath::Clamp((X/SpanX+.5f)*(Cols-1),0.f,Cols-1.001f),V=FMath::Clamp((Z/SpanZ+.5f)*(Rows-1),0.f,Rows-1.001f);int IX=int(U),IZ=int(V);
 return FMath::Lerp(FMath::Lerp(Heights[IZ*Cols+IX],Heights[IZ*Cols+IX+1],U-IX),FMath::Lerp(Heights[(IZ+1)*Cols+IX],Heights[(IZ+1)*Cols+IX+1],U-IX),V-IZ);
}
void ACorridorSurface::SetParameters(){if(!Material)return;Material->SetScalarParameterValue(TEXT("Width"),Width());Material->SetScalarParameterValue(TEXT("Lift"),Lift());Material->SetScalarParameterValue(TEXT("Density"),Density);Material->SetScalarParameterValue(TEXT("Geometry"),Geometry?1:0);Material->SetScalarParameterValue(TEXT("Roughness"),Roughness);Material->SetVectorParameterValue(TEXT("Hero"),FLinearColor(Hero.X,Hero.Y,0));}
void ACorridorSurface::Build(){
 if(!Cols)return;double Start=FPlatformTime::Seconds();int NX=Cols,NZ=Rows;
 TArray<FVector> V;TArray<FVector2D> UV;TArray<int32> T;V.Reserve(NX*NZ);UV.Reserve(NX*NZ);T.Reserve((NX-1)*(NZ-1)*6);
 for(int Z=0;Z<NZ;Z++)for(int X=0;X<NX;X++){
  int I=Z*NX+X;float WX=(X/float(NX-1)-.5f)*SpanX,WZ=(Z/float(NZ-1)-.5f)*SpanZ;
  V.Add(ToWorld(WX,Base(WX,WZ)+(Geometry?Flake(WX,WZ,Width(),Density,Lift()):0),WZ));UV.Add(FVector2D(X/float(NX-1),Z/float(NZ-1)));
  if(X<NX-1&&Z<NZ-1)T.Append({I,I+1,I+NX,I+1,I+NX+1,I+NX});
 }
 Terrain->ClearAllMeshSections();FillSection(Terrain,V,T,UV);Triangles=T.Num()/3;
 Lifted->ClearAllMeshSections();if(Geometry)BuildHero();SetParameters();BuildMs=(FPlatformTime::Seconds()-Start)*1000;
 FHitResult Hit;FCollisionQueryParams Query;Query.bTraceComplex=true;
 FVector Probe=ToWorld(Hero.X+Width()*.5f,100,Hero.Y);
 bool Valid=GetWorld()->LineTraceSingleByChannel(Hit,Probe,Probe-FVector(0,0,20000),ECC_Visibility,Query);
 if(!Valid||Hit.GetComponent()!=(Geometry?Lifted:Terrain)||Hit.Normal.Z<=0){UE_LOG(LogTemp,Error,TEXT("CORRIDOR_COLLISION_CHECK_FAILED %s"),Geometry?TEXT("B"):TEXT("A"));}
 else {UE_LOG(LogTemp,Display,TEXT("CORRIDOR_COLLISION_OK %s height %.2f"),Geometry?TEXT("B lifted flake"):TEXT("A base terrain"),Hit.Location.Z*.01);}
}
void ACorridorSurface::BuildHero(){
 const int Rings=12,Segments=64,Count=1+Rings*Segments;TArray<FVector> V;V.SetNum(Count*2);TArray<FVector2D> UV;UV.SetNumZeroed(Count*2);TArray<int32> T;
 V[0]=ToWorld(Hero.X,Base(Hero.X,Hero.Y)+Lift()*.3f,Hero.Y);
 for(int R=1;R<=Rings;R++)for(int A=0;A<Segments;A++){
  float Angle=A*2*PI/Segments,RR=R/float(Rings),Shape=1+.08f*FMath::Sin(Angle*3)+.045f*FMath::Cos(Angle*7);
  float X=RR*FMath::Cos(Angle)*Width()*.7f*Shape,Z=RR*FMath::Sin(Angle)*Width()*.55f*Shape;int I=1+(R-1)*Segments+A;
  V[I]=ToWorld(Hero.X+X,Base(Hero.X+X,Hero.Y+Z)+Lift()*(.3f+3*FMath::Pow((X/(Width()*.8f)+1)*.5f,4)),Hero.Y+Z);UV[I]=FVector2D(X/Width()+.5f,Z/Width()+.5f);
 }
 for(int A=0;A<Segments;A++)T.Append({0,1+A,1+(A+1)%Segments});
 for(int R=1;R<Rings;R++)for(int A=0;A<Segments;A++){int B=1+(R-1)*Segments+A,C=1+(R-1)*Segments+(A+1)%Segments;T.Append({B,B+Segments,C,C,B+Segments,C+Segments});}
 int Top=T.Num();for(int I=0;I<Count;I++){V[I+Count]=V[I]-FVector(0,0,6);UV[I+Count]=UV[I];}
 for(int I=0;I<Top;I+=3)T.Append({T[I]+Count,T[I+2]+Count,T[I+1]+Count});
 for(int A=0;A<Segments;A++){int B=1+(Rings-1)*Segments+A,C=1+(Rings-1)*Segments+(A+1)%Segments;T.Append({B,C,B+Count,C,C+Count,B+Count});}
 FillSection(Lifted,V,T,UV);Triangles+=T.Num()/3;
}
ACorridorWalker::ACorridorWalker(){PrimaryActorTick.bCanEverTick=true;GetCapsuleComponent()->InitCapsuleSize(22,85);Camera=CreateDefaultSubobject<UCameraComponent>(TEXT("Camera"));Camera->SetupAttachment(GetCapsuleComponent());Camera->SetRelativeLocation(FVector(0,0,70));Camera->bUsePawnControlRotation=true;Camera->FieldOfView=65;GetCharacterMovement()->MaxWalkSpeed=300;GetCharacterMovement()->JumpZVelocity=400;GetCharacterMovement()->MaxStepHeight=35;GetCharacterMovement()->SetWalkableFloorAngle(65);}
void ACorridorWalker::BeginPlay(){Super::BeginPlay();Surface=GetWorld()->SpawnActor<ACorridorSurface>();Preset(2);auto PC=Cast<APlayerController>(Controller);if(PC){PC->bShowMouseCursor=true;PC->SetInputMode(FInputModeGameAndUI());}FParse::Value(FCommandLine::Get(),TEXT("CorridorExport="),ExportFolder);if(!ExportFolder.IsEmpty()){IFileManager::Get().MakeDirectory(*ExportFolder,true);Surface->Geometry=false;Surface->Build();Preset(0);}}
void ACorridorWalker::Place(const FVector& Eye,const FVector& Look){SetActorLocation(Eye-FVector(0,0,70),false,nullptr,ETeleportType::TeleportPhysics);GetCharacterMovement()->StopMovementImmediately();if(Controller)Controller->SetControlRotation((Look-Eye).Rotation());}
void ACorridorWalker::Preset(int Index){
 if(!Surface)return;View=Index;Replay=false;Fly=Index!=2;GetCharacterMovement()->SetMovementMode(Fly||Menu?MOVE_Flying:MOVE_Walking);
 auto H=Surface->Hero;FVector Target=ACorridorSurface::ToWorld(H.X,Surface->Base(H.X,H.Y)+Surface->Lift(),H.Y);
 if(Index==0)Place(FVector(0,0,5500),FVector(1,0,0));else if(Index==1)Place(Target+ACorridorSurface::ToWorld(Surface->Width()+2,1,-3),Target);else {FVector Eye=Target+ACorridorSurface::ToWorld(Surface->Width()+2,1.1f,-7);float X=Eye.Y*.01f,Z=Eye.X*.01f;Eye.Z=FMath::Max(Eye.Z,double((Surface->Base(X,Z)+ACorridorSurface::Flake(X,Z,Surface->Width(),Surface->Density,Surface->Lift())+1.7f)*100));Place(Eye,Target);}
}
void ACorridorWalker::Switch(bool RealGeometry){Surface->Geometry=RealGeometry;Surface->Build();Preset(View);}
void ACorridorWalker::ToggleMenu(){Menu=!Menu;GetCharacterMovement()->SetMovementMode(Menu||Fly?MOVE_Flying:MOVE_Walking);auto PC=Cast<APlayerController>(Controller);if(!PC)return;PC->bShowMouseCursor=Menu;if(Menu)PC->SetInputMode(FInputModeGameAndUI());else PC->SetInputMode(FInputModeGameOnly());}
void ACorridorWalker::Tick(float DT){
 Camera->AspectRatio=1;Camera->bOverrideAspectRatioAxisConstraint=true;Camera->SetAspectRatioAxisConstraint(EAspectRatioAxisConstraint::AspectRatio_MaintainYFOV);
 Super::Tick(DT);FrameMs=FMath::Lerp(FrameMs,DT*1000,.05f);auto PC=Cast<APlayerController>(Controller);if(!PC||!Surface)return;
 if(!ExportFolder.IsEmpty()){
  ExportAge+=FMath::Min(DT,.1f);if(ExportAge>3&&!ExportShot){const TCHAR* Names[]={TEXT("Overhead"),TEXT("Raking"),TEXT("Ground")};FString File=ExportFolder/FString::Printf(TEXT("%s-%s.png"),ExportStage<3?TEXT("A"):TEXT("B"),Names[ExportStage%3]);FScreenshotRequest::RequestScreenshot(File,true,false);ExportShot=true;UE_LOG(LogTemp,Display,TEXT("CORRIDOR_EXPORT %s"),*File);}
  if(ExportAge>5){ExportStage++;ExportAge=0;ExportShot=false;if(ExportStage==6){UE_LOG(LogTemp,Display,TEXT("CORRIDOR_EXPORT_COMPLETE"));PC->ConsoleCommand(TEXT("quit"));ExportFolder.Empty();return;}if(Surface->Geometry!=(ExportStage>=3)){Surface->Geometry=ExportStage>=3;Surface->Build();}Preset(ExportStage%3);}return;
 }
 auto Press=[PC](FKey K){return PC->WasInputKeyJustPressed(K);};
 if(Press(EKeys::Tab)||Press(EKeys::Escape))ToggleMenu();
 if(Press(EKeys::One))Switch(false);if(Press(EKeys::Two))Switch(true);
 if(Press(EKeys::O))Preset(0);if(Press(EKeys::R))Preset(1);if(Press(EKeys::Home))Preset(2);
 if(Press(EKeys::P)){Replay=!Replay;PathIndex=0;GetCharacterMovement()->SetMovementMode(MOVE_Flying);}
 if(Press(EKeys::F9))FScreenshotRequest::RequestScreenshot(FPaths::ProjectSavedDir()/TEXT("Screenshots/Corridor.png"),true,true);
 bool Rebuild=false;
 if(Press(EKeys::LeftBracket)){Surface->Exaggeration=FMath::Max(1.f,Surface->Exaggeration-2);Rebuild=true;}
 if(Press(EKeys::RightBracket)){Surface->Exaggeration=FMath::Min(60.f,Surface->Exaggeration+2);Rebuild=true;}
 if(Press(EKeys::Comma)){Surface->ReferenceWidth=FMath::Max(20.f,Surface->ReferenceWidth-5);Rebuild=true;}
 if(Press(EKeys::Period)){Surface->ReferenceWidth=FMath::Min(80.f,Surface->ReferenceWidth+5);Rebuild=true;}
 if(Press(EKeys::Hyphen)){Surface->Density=FMath::Max(.3f,Surface->Density-.1f);Rebuild=true;}
 if(Press(EKeys::Equals)){Surface->Density=FMath::Min(2.f,Surface->Density+.1f);Rebuild=true;}
 if(Press(EKeys::K)){Surface->Roughness=FMath::Max(.2f,Surface->Roughness-.05f);Surface->SetParameters();}
 if(Press(EKeys::L)){Surface->Roughness=FMath::Min(.95f,Surface->Roughness+.05f);Surface->SetParameters();}
 if(Press(EKeys::N)){Surface->MetersPerMicron=FMath::Max(.04f,Surface->MetersPerMicron-.01f);Rebuild=true;}
 if(Press(EKeys::M)){Surface->MetersPerMicron=FMath::Min(.2f,Surface->MetersPerMicron+.01f);Rebuild=true;}
 if(Rebuild){Surface->Build();Preset(View);}
 if(Replay&&!Surface->CameraPath.IsEmpty()){
  FVector Eye=FMath::VInterpConstantTo(Camera->GetComponentLocation(),Surface->CameraPath[PathIndex],DT,200);
  FVector Look=Surface->CameraPath[FMath::Min(PathIndex+2,Surface->CameraPath.Num()-1)]+FVector(1,0,0);Place(Eye,Look);
  if(FVector::Dist(Eye,Surface->CameraPath[PathIndex])<3)PathIndex++;if(PathIndex>=Surface->CameraPath.Num())Replay=false;return;
 }
 if(Menu){GetCharacterMovement()->StopMovementImmediately();return;}
 float MX,MY;PC->GetInputMouseDelta(MX,MY);AddControllerYawInput(MX*.25f);AddControllerPitchInput(MY*.25f);
 float F=(PC->IsInputKeyDown(EKeys::W)||PC->IsInputKeyDown(EKeys::RightMouseButton)?1.f:0)-(PC->IsInputKeyDown(EKeys::S)?1.f:0),R=(PC->IsInputKeyDown(EKeys::D)?1.f:0)-(PC->IsInputKeyDown(EKeys::A)?1.f:0);
 FRotator Yaw(0,GetControlRotation().Yaw,0);AddMovementInput(Yaw.Vector(),F);AddMovementInput(FRotationMatrix(Yaw).GetUnitAxis(EAxis::Y),R);if(Press(EKeys::SpaceBar))Jump();
 if(GetActorLocation().Z<-1000)Preset(2);
}
void ACorridorHUD::DrawHUD(){
 Super::DrawHUD();auto W=Cast<ACorridorWalker>(GetOwningPawn());if(!W||!W->Surface||!Canvas)return;auto S=W->Surface;
 DrawRect(FLinearColor(0,0,0,.85f),12,12,600,W->Menu?335:92);
 float Y=22;auto Line=[&](FString Text){DrawText(Text,FLinearColor::White,24,Y,nullptr,1);Y+=22;};
 Line(FString::Printf(TEXT("SKIN CORRIDOR / %s / %s"),S->Geometry?TEXT("B: GEOMETRY + COLLISION"):TEXT("A: SHADER ONLY"),W->View==0?TEXT("Overhead"):W->View==1?TEXT("Raking"):TEXT("Ground")));
 Line(FString::Printf(TEXT("Frame %.1f ms | %d triangles | Rebuild %.0f ms"),W->FrameMs,S->Triangles,S->BuildMs));
 Line(TEXT("Tab: controls / mouse capture | WASD + mouse | Space: jump"));
 if(W->Menu){Line(TEXT("1: shader A   2: geometry B   O: overhead   R: raking   Home: ground"));Line(TEXT("P: shared reference camera replay (flythrough)   F9: screenshot"));
 Line(FString::Printf(TEXT("[,] vertical exaggeration %.0fx  |  , . flake width %.0f um"),S->Exaggeration,S->ReferenceWidth));
 Line(FString::Printf(TEXT("- + density %.1f  |  K L roughness %.2f"),S->Density,S->Roughness));
 Line(FString::Printf(TEXT("N M display scale %.2f meters / um"),S->MetersPerMicron));
 Line(TEXT("Changes rebuild matching collision. Press Tab to start walking."));Line(TEXT("GelSight Z uncalibrated. Flake heights are artistic estimates."));Line(TEXT("Physical reference width and vertical exaggeration are separate."));Line(TEXT("Console: stat unit / stat gpu to measure hardware cost."));}
}
ACorridorGameMode::ACorridorGameMode(){DefaultPawnClass=ACorridorWalker::StaticClass();HUDClass=ACorridorHUD::StaticClass();}
