namespace Lightbug.CharacterControllerPro.Implementation
{

/// <summary>
/// This struct contains all the inputs actions available for the character to interact with.
/// </summary>
[System.Serializable]
public struct CharacterActions 
{
    
    // Bool actions
	public BoolAction @interaction;
	public BoolAction @action;
	public BoolAction @jump;
	public BoolAction @turbo;
	public BoolAction @run;
	public BoolAction @camera;
	public BoolAction @skate;
	public BoolAction @transfer;
	public BoolAction @pause;
	public BoolAction @tleft;
	public BoolAction @tright;


    // Float actions


    // Vector2 actions
	public Vector2Action @movement;


    public static CharacterActions CreateDefaultActions()
    {
        var actions = new CharacterActions();
        actions.InitializeActions();
        return actions;
    }

    /// <summary>
    /// Reset all the actions.
    /// </summary>
	public void Reset()
	{
		@interaction.Reset();
		@action.Reset();
		@jump.Reset();
		@turbo.Reset();
		@run.Reset();
		@camera.Reset();
		@skate.Reset();
		@transfer.Reset();
		@pause.Reset();
		@tleft.Reset();
		@tright.Reset();


		@movement.Reset();

	}

    /// <summary>
    /// Initializes all the actions by instantiate them. Each action will be instantiated with its specific type (Bool, Float or Vector2).
    /// </summary>
    public void InitializeActions()
    {
		@interaction = new BoolAction();
		@interaction.Initialize();

		@action = new BoolAction();
		@action.Initialize();

		@jump = new BoolAction();
		@jump.Initialize();

		@turbo = new BoolAction();
		@turbo.Initialize();

		@run = new BoolAction();
		@run.Initialize();

		@camera = new BoolAction();
		@camera.Initialize();

		@skate = new BoolAction();
		@skate.Initialize();

		@transfer = new BoolAction();
		@transfer.Initialize();

		@pause = new BoolAction();
		@pause.Initialize();

		@tleft = new BoolAction();
		@tleft.Initialize();

		@tright = new BoolAction();
		@tright.Initialize();



		@movement = new Vector2Action();

    }

    /// <summary>
    /// Updates the values of all the actions based on the current input handler (human).
    /// </summary>
    public void SetValues( InputHandler inputHandler )
    {
        if( inputHandler == null )
			return;
        
		@interaction.value = inputHandler.GetBool( "Interaction" );
		@action.value = inputHandler.GetBool( "Action" );
		@jump.value = inputHandler.GetBool( "Jump" );
		@turbo.value = inputHandler.GetBool( "Turbo" );
		@run.value = inputHandler.GetBool( "Run" );
		@camera.value = inputHandler.GetBool( "Camera" );
		@skate.value = inputHandler.GetBool( "Skate" );
		@transfer.value = inputHandler.GetBool( "Transfer" );
		@pause.value = inputHandler.GetBool( "Pause" );
		@tleft.value = inputHandler.GetBool( "TLeft" );
		@tright.value = inputHandler.GetBool( "TRight" );


		@movement.value = inputHandler.GetVector2( "Movement" );

    }

    /// <summary>
    /// Copies the values of all the actions from an existing set of actions.
    /// </summary>
    public void SetValues( CharacterActions characterActions )
    {	
		@interaction.value = characterActions.interaction.value;
		@action.value = characterActions.action.value;
		@jump.value = characterActions.jump.value;
		@turbo.value = characterActions.turbo.value;
		@run.value = characterActions.run.value;
		@camera.value = characterActions.camera.value;
		@skate.value = characterActions.skate.value;
		@transfer.value = characterActions.transfer.value;
		@pause.value = characterActions.pause.value;
		@tleft.value = characterActions.tleft.value;
		@tright.value = characterActions.tright.value;


		@movement.value = characterActions.movement.value;

    }

    /// <summary>
	/// Update all the actions internal states.
	/// </summary>
    public void Update( float dt )
    {
		@interaction.Update( dt );
		@action.Update( dt );
		@jump.Update( dt );
		@turbo.Update( dt );
		@run.Update( dt );
		@camera.Update( dt );
		@skate.Update( dt );
		@transfer.Update( dt );
		@pause.Update( dt );
		@tleft.Update( dt );
		@tright.Update( dt );

    }


}


}